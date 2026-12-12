using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Tftp.Net.Transfer;

namespace Tftp.Net.Transfer
{
    class TransferOptionSet
    {
        public const int DEFAULT_BLOCKSIZE = 512;
        public const int MIN_BLOCKSIZE = 8;
        public const int MAX_BLOCKSIZE = 65464;
        public const int DEFAULT_TIMEOUT_SECS = 5;

        public bool IncludesBlockSizeOption = false;
        public int BlockSize = DEFAULT_BLOCKSIZE;

        public bool IncludesTimeoutOption = false;
        public int Timeout = DEFAULT_TIMEOUT_SECS;

        public bool IncludesTransferSizeOption = false;
        public long TransferSize = 0;

        public static TransferOptionSet NewDefaultSet()
        {
            return new TransferOptionSet() { IncludesBlockSizeOption = true, IncludesTimeoutOption = true, IncludesTransferSizeOption = true };
        }

        public static TransferOptionSet NewEmptySet()
        {
            return new TransferOptionSet() { IncludesBlockSizeOption = false, IncludesTimeoutOption = false, IncludesTransferSizeOption = false };
        }

        private TransferOptionSet()
        {
        }

        public TransferOptionSet(IEnumerable<TransferOption> options)
        {
            IncludesBlockSizeOption = IncludesTimeoutOption = IncludesTransferSizeOption = false;

            foreach (TransferOption option in options)
            {
                Parse(option);
            }
        }

        /// <summary>
        /// Lowers a requested blocksize to at most <paramref name="maxBlockSize"/>. RFC 2348 lets the server acknowledge
        /// a blocksize that is less than or equal to the one the client requested.
        /// </summary>
        public void LimitBlockSize(int maxBlockSize)
        {
            if (IncludesBlockSizeOption && BlockSize > maxBlockSize)
                BlockSize = maxBlockSize;
        }

        private void Parse(TransferOption option)
        {
            switch (option.Name)
            {
                case "blksize":
                    IncludesBlockSizeOption = ParseBlockSizeOption(option.Value);
                    break;

                case "timeout":
                    IncludesTimeoutOption = ParseTimeoutOption(option.Value);
                    break;

                case "tsize":
                    IncludesTransferSizeOption = ParseTransferSizeOption(option.Value);
                    break;
            }
        }

        public List<TransferOption> ToOptionList()
        {
            List<TransferOption> result = new List<TransferOption>();
            if (IncludesBlockSizeOption)
                result.Add(new TransferOption("blksize", BlockSize.ToString()));

            if (IncludesTimeoutOption)
                result.Add(new TransferOption("timeout", Timeout.ToString()));

            if (IncludesTransferSizeOption)
                result.Add(new TransferOption("tsize", TransferSize.ToString()));

            return result;
        }

        private bool ParseTransferSizeOption(string value)
        {
            return long.TryParse(value, out TransferSize) && TransferSize >= 0;
        }

        private bool ParseTimeoutOption(string value)
        {
            int timeout;
            if (!int.TryParse(value, out timeout))
                return false;

            //Only accept timeouts in the range [1, 255]
            if (timeout < 1 || timeout > 255)
                return false;

            Timeout = timeout;
            return true;
        }

        private bool ParseBlockSizeOption(string value)
        {
            int blockSize;
            if (!int.TryParse(value, out blockSize))
                return false;

            //Only accept block sizes in the range [8, 65464]
            if (blockSize < MIN_BLOCKSIZE || blockSize > MAX_BLOCKSIZE)
                return false;

            BlockSize = blockSize;
            return true;
        }
    }
}
