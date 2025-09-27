using Microsoft.Crm.Sdk.Messages;
using Microsoft.PowerPlatform.Dataverse.Client;
using Dataverse.SchemaSync.Config;

namespace Dataverse.SchemaSync.Services
{
    public class PublishService
    {
        public async Task PublishAsync(EnvironmentConfig cfg)
        {
            var svc = new ServiceClient(cfg.DataverseConnectionString);
            var req = new PublishAllXmlRequest();
            svc.Execute(req);
            Console.WriteLine("Published all customizations.");
        }
    }
}
