using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using System.IO;
using System.Threading;
using System.Net;

namespace Tftp.Net.UnitTests
{
    [TestFixture]
    class TftpClientServer_Test
    {
        public byte[] DemoData = { 1, 2, 3 };
        private bool TransferHasFinished = false;

        [Test]
        public void ClientsReadsFromServer()
        {
            using (TftpServer server = new TftpServer(new IPEndPoint(IPAddress.Loopback, 69)))
            {
                server.OnReadRequest += new TftpServerEventHandler(server_OnReadRequest);
                server.Start();

                TftpClient client = new TftpClient(new IPEndPoint(IPAddress.Loopback, 69));
                using (ITftpTransfer transfer = client.Download("Demo File"))
                {
                    MemoryStream ms = new MemoryStream();
                    transfer.OnFinished += new TftpEventHandler(transfer_OnFinished);
                    transfer.Start(ms);

                    Thread.Sleep(500);
                    Assert.IsTrue(TransferHasFinished);
                }
            }
        }

        [Test]
        public void ServerLowersTheBlockSizeRequestedByTheClient()
        {
            byte[] data = Enumerable.Range(0, 5000).Select(i => (byte)i).ToArray();
            using (TftpServer server = new TftpServer(new IPEndPoint(IPAddress.Loopback, 69)))
            {
                server.MaxBlockSize = 1468;
                server.OnReadRequest += (serverTransfer, endpoint) => serverTransfer.Start(new MemoryStream(data));
                server.Start();

                TftpClient client = new TftpClient(new IPEndPoint(IPAddress.Loopback, 69));
                using (ITftpTransfer transfer = client.Download("Demo File"))
                using (ManualResetEvent finished = new ManualResetEvent(false))
                {
                    MemoryStream received = new MemoryStream();
                    transfer.BlockSize = 1482;
                    transfer.OnFinished += t => finished.Set();
                    transfer.Start(received);

                    Assert.IsTrue(finished.WaitOne(5000));
                    Assert.AreEqual(1468, transfer.BlockSize);
                    CollectionAssert.AreEqual(data, received.ToArray());
                }
            }
        }

        [Test]
        public void MaxBlockSizeDefaultsToTheProtocolMaximum()
        {
            using (TftpServer server = new TftpServer(new IPEndPoint(IPAddress.Loopback, 0)))
            {
                Assert.AreEqual(65464, server.MaxBlockSize);
            }
        }

        [Test]
        public void MaxBlockSizeMustBeAValidBlockSize()
        {
            using (TftpServer server = new TftpServer(new IPEndPoint(IPAddress.Loopback, 0)))
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => server.MaxBlockSize = 7);
                Assert.Throws<ArgumentOutOfRangeException>(() => server.MaxBlockSize = 65465);
                server.MaxBlockSize = 8;
                Assert.AreEqual(8, server.MaxBlockSize);
            }
        }

        void transfer_OnFinished(ITftpTransfer transfer)
        {
            TransferHasFinished = true;
        }

        void server_OnReadRequest(ITftpTransfer transfer, EndPoint client)
        {
            transfer.Start(new MemoryStream(DemoData));
        }
    }
}
