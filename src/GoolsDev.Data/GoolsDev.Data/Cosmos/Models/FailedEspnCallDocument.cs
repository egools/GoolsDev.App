namespace GoolsDev.Data.Cosmos.Models
{
    public record FailedEspnCallDocument(
        Guid Id,
        string GameId,
        object Request,
        string Response);
}
