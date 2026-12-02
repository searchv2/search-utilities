using System;
using System.Security.Cryptography;
using System.Text;

namespace Shared;

/// <summary>
/// Decides which database shard owns a document, and how a document id is made unique across shards.
/// The indexer (which writes) and SearchAPI (which reads) must agree, so the rules live here.
/// </summary>
/// <remarks>
/// A document goes to <c>bucket(hash(url)) % shardCount</c>. The hash is over the url, the document's stable
/// identity, and uses SHA-256 so it is the same in every process and every .NET version (unlike
/// <c>string.GetHashCode</c>). Every shard numbers its own documents, so a document id from one shard can equal
/// one from another; <see cref="TagDocumentId"/> puts the shard number into the top bits to tell them apart.
/// </remarks>
public static class ShardRouter
{
    /// <summary>Logical buckets between the hash and the shards. Fixed, so the hash never changes.</summary>
    public const int BucketCount = 64;

    private const int LocalIdBits = 24;
    private const int MaxLocalId = (1 << LocalIdBits) - 1;
    public const int MaxShards = 127;

    public static int BucketFor(string url)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(url));
        return (int)(BitConverter.ToUInt32(hash, 0) % BucketCount);
    }

    public static int ShardFor(string url, int shardCount)
    {
        CheckShardCount(shardCount);
        return BucketFor(url) % shardCount;
    }

    /// <summary>Combines a shard number and the shard's own document id. With one shard the id is unchanged.</summary>
    public static int TagDocumentId(int shard, int localId)
    {
        if (localId < 0 || localId > MaxLocalId)
            throw new ArgumentOutOfRangeException(nameof(localId), localId,
                $"A shard holds at most {MaxLocalId} documents.");
        if (shard < 0 || shard > MaxShards)
            throw new ArgumentOutOfRangeException(nameof(shard), shard, $"At most {MaxShards + 1} shards.");
        return (shard << LocalIdBits) | localId;
    }

    public static (int Shard, int LocalId) SplitDocumentId(int taggedId) =>
        (taggedId >> LocalIdBits, taggedId & MaxLocalId);

    private static void CheckShardCount(int shardCount)
    {
        if (shardCount < 1 || shardCount > MaxShards + 1)
            throw new ArgumentOutOfRangeException(nameof(shardCount), shardCount, $"Use 1 to {MaxShards + 1} shards.");
    }
}
