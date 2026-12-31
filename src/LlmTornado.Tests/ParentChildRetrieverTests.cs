using LlmTornado.VectorDatabases;

namespace LlmTornado.Tests;

[TestFixture]
public class ParentChildRetrieverTests
{
    [Test]
    public void Search_ReturnsTheParentsOfTheMatchingChunks()
    {
        ParentChildDocumentRetriever retriever = Build("parent-1");

        List<Document> found = retriever.Search([0f]).ToList();

        Assert.That(found.Select(d => d.Id), Is.EqualTo(new[] { "parent-1" }));
    }

    [Test]
    public async Task SearchAsync_ReturnsTheParentsOfTheMatchingChunks()
    {
        ParentChildDocumentRetriever retriever = Build("parent-1");

        List<Document> found = (await retriever.SearchAsync([0f])).ToList();

        Assert.That(found.Select(d => d.Id), Is.EqualTo(new[] { "parent-1" }));
    }

    [Test]
    public async Task Search_ReturnsEachParentOnce_WhenSeveralChunksMatch()
    {
        ParentChildDocumentRetriever retriever = Build("parent-2", "parent-1", "parent-2");

        List<Document> found = retriever.Search([0f]).ToList();
        List<Document> foundAsync = (await retriever.SearchAsync([0f])).ToList();

        Assert.That(found.Select(d => d.Id), Is.EqualTo(new[] { "parent-2", "parent-1" }));
        Assert.That(foundAsync.Select(d => d.Id), Is.EqualTo(new[] { "parent-2", "parent-1" }));
    }

    private static ParentChildDocumentRetriever Build(params string[] chunkParentIds)
    {
        MemoryDocumentStore docStore = new MemoryDocumentStore("docs");
        docStore.SetDocument(new Document("parent-1", "the whole section"));
        docStore.SetDocument(new Document("parent-2", "another section"));

        return new ParentChildDocumentRetriever(new ChunkOnlyVectorDatabase("docs", chunkParentIds), docStore);
    }

    /// <summary>
    /// Answers every query with one chunk per given parent id. The chunk ids are not parent ids, the way
    /// a real store returns chunk ids and records the parent in the metadata.
    /// </summary>
    private class ChunkOnlyVectorDatabase(string collection, string[] parentIds) : IVectorDatabase
    {
        private readonly VectorDocument[] chunks = parentIds
            .Select((parentId, i) => new VectorDocument($"chunk-{i + 1}", "part of the section", new Dictionary<string, object> { ["parent_id"] = parentId }))
            .ToArray();

        public string GetCollectionName() => collection;
        public VectorDocument[] QueryByEmbedding(float[] embedding, TornadoWhereOperator? where = null, int topK = 5, bool includeScore = true) => chunks;
        public Task<VectorDocument[]> QueryByEmbeddingAsync(float[] embedding, TornadoWhereOperator? where = null, int topK = 5, bool includeScore = true) => Task.FromResult(chunks);

        public void AddDocuments(VectorDocument[] documents) => throw new NotSupportedException();
        public VectorDocument[]? GetDocuments(string[] ids) => throw new NotSupportedException();
        public void UpsertDocuments(VectorDocument[] documents) => throw new NotSupportedException();
        public void UpdateDocuments(VectorDocument[] documents) => throw new NotSupportedException();
        public void DeleteDocuments(string[] ids) => throw new NotSupportedException();
        public Task AddDocumentsAsync(VectorDocument[] documents) => throw new NotSupportedException();
        public Task<VectorDocument[]> GetDocumentsAsync(string[] ids) => throw new NotSupportedException();
        public Task UpdateDocumentsAsync(VectorDocument[] documents) => throw new NotSupportedException();
        public Task UpsertDocumentsAsync(VectorDocument[] documents) => throw new NotSupportedException();
        public Task DeleteDocumentsAsync(string[] ids) => throw new NotSupportedException();
        public Task DeleteAllDocumentsAsync() => throw new NotSupportedException();
    }
}
