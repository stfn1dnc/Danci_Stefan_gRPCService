using Danci_Stefan_gRPCService;
using Grpc.Core;
using Grpc.Net.Client;
using gRPCClient.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace gRPCClient.Controllers
{
    public class HomeController : Controller
    {
        private const string GrpcServerUrl = "https://localhost:7078";

        public IActionResult Index() => View();

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }

        // URL: https://localhost:PORT/Home/Unary/3
        [HttpGet("Home/Unary/{no:int}")]
        public async Task<IActionResult> Unary(int no)
        {
            using var channel = GrpcChannel.ForAddress(GrpcServerUrl);
            var client = new Greeter.GreeterClient(channel);

            var reply = await client.SendStatusAsync(new SRequest { No = no });

            return View("ShowStatus", (object)ChangetoDictionary(reply));
        }

        private Dictionary<string, string> ChangetoDictionary(SResponse response)
        {
            var statusDict = new Dictionary<string, string>();

            foreach (StatusInfo status in response.StatusInfo)
                statusDict[status.Author] = status.Description;

            return statusDict;
        }

        
        [HttpGet("Home/ServerStreaming/{seconds:int}")]
        public async Task<IActionResult> ServerStreaming(int seconds)
        {
            using var channel = GrpcChannel.ForAddress(GrpcServerUrl);
            var client = new Greeter.GreeterClient(channel);

            var statusDict = new Dictionary<string, string>();

            using var cts = new CancellationTokenSource();
            cts.CancelAfter(TimeSpan.FromSeconds(seconds));

            using var call = client.SendStatusSS(new SRequest { }, cancellationToken: cts.Token);

            try
            {
                await foreach (var message in call.ResponseStream.ReadAllAsync(cts.Token))
                {
                   
                    if (message.StatusInfo.Count > 0)
                    {
                        statusDict[message.StatusInfo[0].Author] = message.StatusInfo[0].Description;
                    }
                }
            }
            catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.Cancelled)

            {
                // stream cancelled după seconds
            }

            return View("ShowStatus", (object)statusDict);
        }

        
        [HttpGet("Home/ClientStreaming/{nos}")]
        public async Task<IActionResult> ClientStreaming(string nos)
        {
            using var channel = GrpcChannel.ForAddress(GrpcServerUrl);
            var client = new Greeter.GreeterClient(channel);

            var statusDict = new Dictionary<string, string>();

            var statuses = nos.Split(',')
                              .Select(x => int.Parse(x.Trim()))
                              .ToArray();

            using var call = client.SendStatusCS();

            foreach (var sT in statuses)
                await call.RequestStream.WriteAsync(new SRequest { No = sT });

            await call.RequestStream.CompleteAsync();

            var sRes = await call.ResponseAsync;

            foreach (StatusInfo status in sRes.StatusInfo)
                statusDict[status.Author] = status.Description;

            return View("ShowStatus", (object)statusDict);
        }

       
        [HttpGet("Home/BiDirectionalStreaming/{nos}")]
        public async Task<IActionResult> BiDirectionalStreaming(string nos)
        {
            using var channel = GrpcChannel.ForAddress(GrpcServerUrl);
            var client = new Greeter.GreeterClient(channel);

            var statusDict = new Dictionary<string, string>();

            var statusNo = nos.Split(',')
                              .Select(x => int.Parse(x.Trim()))
                              .ToArray();

            using var call = client.SendStatusBD();

            var responseReaderTask = Task.Run(async () =>
            {
                while (await call.ResponseStream.MoveNext())
                {
                    var response = call.ResponseStream.Current;
                    foreach (StatusInfo status in response.StatusInfo)
                        statusDict[status.Author] = status.Description;
                }
            });

            foreach (var sT in statusNo)
                await call.RequestStream.WriteAsync(new SRequest { No = sT });

            await call.RequestStream.CompleteAsync();

            await responseReaderTask;

            return View("ShowStatus", (object)statusDict);
        }
    }
}
