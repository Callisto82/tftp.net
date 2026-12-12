using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using Tftp.Net.Transfer;

namespace Tftp.Net.Transfer.States
{
    class StartIncomingRead : BaseState
    {
        private readonly IEnumerable<TransferOption> optionsRequestedByClient;
        private readonly int maxBlockSize;

        public StartIncomingRead(IEnumerable<TransferOption> optionsRequestedByClient)
            : this(optionsRequestedByClient, TransferOptionSet.MAX_BLOCKSIZE)
        {
        }

        public StartIncomingRead(IEnumerable<TransferOption> optionsRequestedByClient, int maxBlockSize)
        {
            this.optionsRequestedByClient = optionsRequestedByClient;
            this.maxBlockSize = maxBlockSize;
        }

        public override void OnStateEnter()
        {
            Context.ProposedOptions = new TransferOptionSet(optionsRequestedByClient);
            Context.ProposedOptions.LimitBlockSize(maxBlockSize);
        }

        public override void OnStart()
        {
            Context.FillOrDisableTransferSizeOption();
            Context.FinishOptionNegotiation(Context.ProposedOptions);
            List<TransferOption> options = Context.NegotiatedOptions.ToOptionList();
            if (options.Count > 0)
            {
                Context.SetState(new SendOptionAcknowledgementForReadRequest());
            }
            else
            {
                //Otherwise just start sending
                Context.SetState(new Sending());
            }
        }

        public override void OnCancel(TftpErrorPacket reason)
        {
            Context.SetState(new CancelledByUser(reason));
        }
    }
}
