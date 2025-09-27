using Microsoft.Crm.Sdk.Messages;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Dataverse.SchemaSync.Config;

namespace Dataverse.SchemaSync.Services
{
    public class BulkDeleteService
    {
        public async Task<Guid> BulkDeleteAsync(EnvironmentConfig cfg, IEnumerable<string> entityLogicalNames)
        {
            var svc = new ServiceClient(cfg.DataverseConnectionString);
            var queries = entityLogicalNames.Select(n => new QueryExpression(n) { Criteria = new FilterExpression() }).ToArray();

            var req = new BulkDeleteRequest
            {
                JobName = $"SchemaSync BulkDelete {DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss}Z",
                QuerySet = queries,
                StartDateTime = DateTime.UtcNow,
                SendEmailNotification = false,
                ToRecipients = Array.Empty<Guid>(),
                CCRecipients = Array.Empty<Guid>(),
                RecurrencePattern = string.Empty
            };
            var resp = (BulkDeleteResponse)svc.Execute(req);
            return resp.JobId;
        }

        public async Task WaitAsync(EnvironmentConfig cfg, Guid jobId, TimeSpan poll)
        {
            var svc = new ServiceClient(cfg.DataverseConnectionString);
            while (true)
            {
                var op = svc.Retrieve("bulkdeleteoperation", jobId, new ColumnSet("statecode", "statuscode"));
                int state = ((OptionSetValue)op["statecode"]).Value;
                if (state == 3) return; // Completed
                await Task.Delay(poll);
            }
        }
    }
}
