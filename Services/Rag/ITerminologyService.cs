using ConfluenceRetrievalApi.Models.Rag;

namespace ConfluenceRetrievalApi.Services.Rag;

public interface ITerminologyService
{
    RetrievalQuery Expand(RetrievalQuery query);
}
