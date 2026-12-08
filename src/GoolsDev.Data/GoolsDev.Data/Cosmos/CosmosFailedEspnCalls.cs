using GoolsDev.Data.Cosmos.Models;
using Microsoft.Azure.Cosmos;

namespace GoolsDev.Data.Cosmos
{
    public interface ICosmosFailedEspnCalls
    {
        Task<ItemResponse<FailedEspnCallDocument>> LogFailedCall(FailedEspnCallDocument failedCall);
    }

    public class CosmosFailedEspnCalls(CosmosClient cosmosClient) : ICosmosFailedEspnCalls
    {
        private readonly Container _callsContainer = cosmosClient.GetContainer("cosmos-bmgc-goolsdev", "failed-espn-calls");

        public async Task<ItemResponse<FailedEspnCallDocument>> LogFailedCall(FailedEspnCallDocument failedCall)
        {
            return await _callsContainer.UpsertItemAsync(failedCall, new PartitionKey(failedCall.GameId));
        }
    }
}
