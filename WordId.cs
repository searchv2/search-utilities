using System;
using System.Security.Cryptography;
using System.Text;

namespace Shared;

/// <summary>
/// The id of a word, derived from the word itself. Every database shard therefore gives a word the same id
/// without any coordination, which is what lets the search API take the word ids of a query from one shard and
/// use them on all the others. A collision (two words with one id) is possible in theory but not silent: the
/// unique <c>word.name</c> and the primary key <c>word.id</c> make the second insert fail.
/// </summary>
public static class WordId
{
    /// <summary>The id of a word that has been through <see cref="TextNormalizer.Fold"/>.</summary>
    public static long For(string foldedWord)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(foldedWord));
        return BitConverter.ToInt64(hash, 0) & long.MaxValue; // keep it positive
    }
}
