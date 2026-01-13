using Grpc.Core;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Danci_Stefan_gRPCService.Services
{
    public class GreeterService : Greeter.GreeterBase
    {
        public override Task<SResponse> SendStatus(SRequest request, ServerCallContext context)
        {
            List<StatusInfo> statusList = StatusRepo();
            var sRes = new SResponse();

            int index = request.No - 1;
            if (index >= 0 && index < statusList.Count)
            {
                sRes.StatusInfo.Add(statusList[index]);
            }

            return Task.FromResult(sRes);
        }

        private List<StatusInfo> StatusRepo()
        {
            return new List<StatusInfo>
            {
                new StatusInfo { Author = "Randy",  Description = "Task 1 in progess" },
                new StatusInfo { Author = "John",   Description = "Task 1 just started" },
                new StatusInfo { Author = "Miriam", Description = "Finished all tasks" },
                new StatusInfo { Author = "Petra",  Description = "Task 2 finished" },
                new StatusInfo { Author = "Steve",  Description = "Task 2 in progress" }
            };
        }

        public override async Task SendStatusSS(
            SRequest request,
            IServerStreamWriter<SResponse> responseStream,
            ServerCallContext context)
        {
            List<StatusInfo> statusList = StatusRepo();
            int i = 0;

            while (!context.CancellationToken.IsCancellationRequested)
            {
                if (i >= statusList.Count) i = 0; 

                var sRes = new SResponse();
                sRes.StatusInfo.AddRange(statusList.Skip(i).Take(1)); 

                await responseStream.WriteAsync(sRes);
                i++;

                await Task.Delay(1000, context.CancellationToken);
            }
        }

        public override async Task<SResponse> SendStatusCS(
            IAsyncStreamReader<SRequest> requestStream,
            ServerCallContext context)
        {
            List<StatusInfo> statusList = StatusRepo();
            SResponse sRes = new SResponse();

            await foreach (var message in requestStream.ReadAllAsync(context.CancellationToken))
            {
                int index = message.No - 1;
                if (index >= 0 && index < statusList.Count)
                {
                    sRes.StatusInfo.AddRange(statusList.Skip(index).Take(1)); 
                }
            }

            return sRes;
        }

        public override async Task SendStatusBD(
            IAsyncStreamReader<SRequest> requestStream,
            IServerStreamWriter<SResponse> responseStream,
            ServerCallContext context)
        {
            List<StatusInfo> statusList = StatusRepo();

            await foreach (var message in requestStream.ReadAllAsync(context.CancellationToken))
            {
                int index = message.No - 1;

                if (index >= 0 && index < statusList.Count)
                {
                    var sRes = new SResponse();
                    sRes.StatusInfo.AddRange(statusList.Skip(index).Take(1)); 
                    await responseStream.WriteAsync(sRes);
                }
            }
        }
    }
}
