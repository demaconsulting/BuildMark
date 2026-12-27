// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System.Text;
using SharpYaml;
using SharpYaml.Events;
using SharpYaml.Model;

namespace DemaConsulting.BuildMark.Configuration;

/// <summary>
///     The part of <see cref="BuildMarkConfigReader" /> that loads the YAML text into SharpYaml's node tree.
/// </summary>
/// <remarks>
///     <para>
///         Kept in its own file so that everything that depends on how SharpYaml loads text is in one place: the
///         fixed limits, the checks that the node tree does not make for itself, and the conversion of a failure
///         into the reason and position that a diagnostic reports. The rest of the reader only reads the tree.
///     </para>
///     <para>
///         The tree is built only with <c>YamlSerializer.Deserialize&lt;YamlElement&gt;</c> and explicit options: a
///         nesting limit of <see cref="MaxNestingDepth" /> levels (a deeper document would overflow the stack, which
///         ends the process and cannot be caught) and an alias expansion limit of <see cref="MaxAliasExpansion" />
///         nodes (an alias bomb). The unbounded model loader of SharpYaml (<c>YamlStream.Load</c>) has no alias
///         expansion limit and is never used. The text is always parsed as a string, never as a stream, because the
///         file has been decoded before it gets here.
///     </para>
///     <para>
///         The deserializer reads only the first document and accepts a repeated key, so the whole text is first
///         read as parsing events (no tree is built): that finds a syntax error in any document, an alias of an
///         anchor that its document did not define earlier, and a repeated key in any mapping, which are reported as
///         <see cref="YamlException" /> with the position of the problem, as the reader has always reported them.
///         Only the first document is used; later documents are checked but otherwise ignored. The class holds no
///         state and is thread-safe.
///     </para>
/// </remarks>
public static partial class BuildMarkConfigReader
{
    /// <summary>
    ///     The fixed nesting limit, in levels of mappings and sequences.
    /// </summary>
    private const int MaxNestingDepth = 64;

    /// <summary>
    ///     The fixed limit on the number of nodes that the aliases of a document may expand to.
    /// </summary>
    private const int MaxAliasExpansion = 100_000;

    /// <summary>
    ///     Loads the first document of the text.
    /// </summary>
    /// <remarks>
    ///     A syntax error anywhere in the text takes precedence over the other failures, because the whole text is
    ///     read before the first document is used. Stateless and thread-safe.
    /// </remarks>
    /// <param name="yaml">The YAML text. Must not be null.</param>
    /// <returns>
    ///     The root node of the first document, or null for an empty or comment-only text. A document that holds
    ///     only a marker (<c>---</c>) is an empty scalar.
    /// </returns>
    /// <exception cref="YamlException">
    ///     Thrown when the text is not valid YAML, is nested beyond <see cref="MaxNestingDepth" /> levels, expands
    ///     aliases beyond <see cref="MaxAliasExpansion" /> nodes, or repeats a key within one mapping; the exception
    ///     carries the position of the problem.
    /// </exception>
    private static YamlElement? LoadDocument(string yaml)
    {
        // Read the whole text as events first: this finds what the tree does not check
        CheckEvents(yaml);

        // Build the tree of the first document with the bounded deserializer
        var options = new YamlSerializerOptions
        {
            MaxDepth = MaxNestingDepth,
            MaxAliasExpansion = MaxAliasExpansion,
            Schema = YamlSchemaKind.Core,
        };

        return YamlSerializer.Deserialize<YamlElement>(yaml, options);
    }

    /// <summary>
    ///     Reads the whole text as parsing events and checks everything that the tree would not.
    /// </summary>
    /// <remarks>
    ///     The checks are made document by document in the order of the text, so the first problem found is the one
    ///     reported. See <see cref="EventChecker" /> for what is checked. Stateless and thread-safe.
    /// </remarks>
    /// <param name="yaml">The YAML text. Must not be null.</param>
    /// <exception cref="YamlException">Thrown for the first problem found.</exception>
    private static void CheckEvents(string yaml)
    {
        using var reader = new StringReader(yaml);
        var parser = Parser.CreateParser(reader, MaxNestingDepth);
        var checker = new EventChecker();

        while (parser.MoveNext())
        {
            if (parser.Current is { } current)
            {
                checker.Check(current);
            }
        }
    }

    /// <summary>
    ///     Describes a YAML failure for a message shown to the user.
    /// </summary>
    /// <remarks>
    ///     The <see cref="Exception.Message" /> of a SharpYaml failure starts with its own zero-based position, which
    ///     the diagnostic reports as a one-based line of its own, so the message is the
    ///     <see cref="YamlException.Reason" />. An exception that has no reason is described by its message alone.
    ///     Stateless and thread-safe.
    /// </remarks>
    /// <param name="exception">The failure. Must not be null.</param>
    /// <returns>The reason for the failure.</returns>
    private static string Describe(YamlException exception) =>
        string.IsNullOrEmpty(exception.Reason) ? exception.Message : exception.Reason;

    /// <summary>
    ///     Gets the keys and values of a mapping, in document order.
    /// </summary>
    /// <remarks>
    ///     SharpYaml's annotations allow a mapping to hold a null value, but loading the text never produces one: a
    ///     key with no value has an empty scalar as its value. The annotation is resolved here, once, so that the
    ///     readers can rely on every value being a node. Stateless and thread-safe.
    /// </remarks>
    /// <param name="mapping">The mapping. Must not be null.</param>
    /// <returns>The key and value of each entry, in document order.</returns>
    private static IEnumerable<(YamlElement Key, YamlElement Value)> EntriesOf(YamlMapping mapping) =>
        mapping.Select(entry => (entry.Key, entry.Value!));

    /// <summary>
    ///     Gets the text of a scalar exactly as it was written, whatever its style or type.
    /// </summary>
    /// <remarks>
    ///     <c>123</c>, <c>true</c>, <c>~</c>, and an empty value are all kept as their written text (an empty
    ///     value is the empty string), as they always have been. Stateless and thread-safe.
    /// </remarks>
    /// <param name="scalar">The scalar node. Must not be null.</param>
    /// <returns>The written text of the scalar.</returns>
    private static string TextOf(YamlValue scalar) => scalar.Scalar.Value ?? string.Empty;

    /// <summary>
    ///     Gets the one-based line that a diagnostic reports for a position.
    /// </summary>
    /// <remarks>
    ///     SharpYaml counts lines from zero; a diagnostic counts from one. This is the one place where the two are
    ///     converted. Stateless and thread-safe.
    /// </remarks>
    /// <param name="mark">The position as SharpYaml counts it.</param>
    /// <returns>The one-based line.</returns>
    private static int LineOf(Mark mark) => mark.Line + 1;

    /// <summary>
    ///     Gets the position where a node starts, as SharpYaml counts it (from zero).
    /// </summary>
    /// <remarks>
    ///     A node that an alias produced keeps the position of the anchor it copies. Stateless and thread-safe.
    /// </remarks>
    /// <param name="node">The node. Must not be null.</param>
    /// <returns>The start mark; the default mark for a node of an unknown kind.</returns>
    private static Mark StartOf(YamlElement node) =>
        node switch
        {
            YamlValue value => value.Scalar.Start,
            YamlMapping mapping => mapping.MappingStart.Start,
            YamlSequence sequence => sequence.SequenceStart.Start,
            _ => default,
        };

    /// <summary>
    ///     Checks the parsing events of one text for an unknown alias and for a repeated key.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Anchors belong to one document, so an alias is checked against the anchors of its own document only.
    ///         An alias is not a <see cref="NodeEvent" /> in SharpYaml, so it is checked explicitly, and an alias used
    ///         as a mapping key takes part in the repeated-key check as the scalar it stands for. As the reader has
    ///         always done, a repeated alias key is reported at the position of the anchor it copies.
    ///     </para>
    ///     <para>
    ///         A key is compared by its text with an ordinal comparison, whether it is plain or quoted, so
    ///         <c>a</c> and <c>'a'</c> repeat each other. A key that is a sequence or a mapping is compared by the
    ///         nodes it holds, in order, as the reader has always done. The reasons are worded as the reader has
    ///         always worded them. Not thread-safe; one instance serves one read.
    ///     </para>
    /// </remarks>
    private sealed class EventChecker
    {
        /// <summary>
        ///     The text of the scalar each anchor of the document names (null on a collection) and where the
        ///     anchored node starts.
        /// </summary>
        private readonly Dictionary<string, (string? Text, Mark Start)> _anchors = new(StringComparer.Ordinal);

        /// <summary>
        ///     One entry per open collection: the key set of a mapping, or null for a sequence.
        /// </summary>
        private readonly Stack<MappingKeys?> _open = new();

        /// <summary>
        ///     The collections that are being read as mapping keys, innermost first; empty when no such key is open.
        /// </summary>
        private readonly Stack<CollectionKey> _collectionKeys = new();

        /// <summary>
        ///     Checks the next parsing event.
        /// </summary>
        /// <param name="current">The event. Must not be null.</param>
        /// <exception cref="YamlException">Thrown when the event is the first problem of the text.</exception>
        public void Check(ParsingEvent current)
        {
            // A document starts afresh: anchors do not carry from one document to the next
            if (current is DocumentStart)
            {
                _anchors.Clear();
            }
            else if (current is MappingEnd)
            {
                CloseCollection('}');
            }
            else if (current is SequenceEnd)
            {
                CloseCollection(']');
            }
            else if (current is NodeEvent or AnchorAlias)
            {
                // Every other event of interest is a node: an alias, a scalar, or the start of a collection
                CheckNode(current);
            }
        }

        /// <summary>
        ///     Takes the end of a collection: its key set closes, and so may the collection that is a key.
        /// </summary>
        /// <param name="end">The closing character of the collection.</param>
        private void CloseCollection(char end)
        {
            _open.Pop();
            EndCollection(end);
        }

        /// <summary>
        ///     Checks one node: an alias, a scalar, or the start of a collection.
        /// </summary>
        /// <param name="current">The event of the node. Must not be null.</param>
        private void CheckNode(ParsingEvent current)
        {
            // An alias must name an anchor that the document defined earlier
            var aliased = default((string? Text, Mark Start));
            if (current is AnchorAlias alias && !_anchors.TryGetValue(alias.Value, out aliased))
            {
                throw new YamlException(alias.Start, alias.End, $"The anchor '{alias.Value}' does not exists");
            }

            // A node inside a mapping is alternately a key and a value
            var keys = _open.Count > 0 ? _open.Peek() : null;
            var isKey = keys is not null && keys.NextIsKey();

            // A node inside a collection that is a key belongs to that key, and to the keys that hold it
            foreach (var collectionKey in _collectionKeys)
            {
                collectionKey.Append(current, aliased.Text);
            }

            if (isKey)
            {
                CheckKey(keys!, current, aliased);
            }

            // An anchor stands for the text of a scalar, and for no text when it is on a collection
            if (current is NodeEvent { Anchor: { Length: > 0 } anchor })
            {
                _anchors[anchor] = ((current as Scalar)?.Value, current.Start);
            }

            // A collection holds the nodes that follow it until its end
            if (current is MappingStart)
            {
                _open.Push(new MappingKeys());
            }
            else if (current is SequenceStart)
            {
                _open.Push(null);
            }
        }

        /// <summary>
        ///     Checks a node that is a key of a mapping.
        /// </summary>
        /// <param name="keys">The key set of the mapping.</param>
        /// <param name="current">The event of the key. Must not be null.</param>
        /// <param name="aliased">What the key stands for when it is an alias.</param>
        private void CheckKey(MappingKeys keys, ParsingEvent current, (string? Text, Mark Start) aliased)
        {
            // A key that is a collection is compared when it ends, by what it holds; the keys of a mapping inside
            // it are checked on their own, like the keys of any mapping
            if (current is MappingStart or SequenceStart)
            {
                var collectionKey = new CollectionKey(keys, current.Start);
                collectionKey.Append(current, null);
                _collectionKeys.Push(collectionKey);
                return;
            }

            // A scalar key, or the scalar that an alias stands for, is compared by its text
            var keyText = current is Scalar scalarKey ? scalarKey.Value : aliased.Text;
            if (keyText is not null && !keys.Add(keyText))
            {
                var keyStart = current is AnchorAlias ? aliased.Start : current.Start;
                throw new YamlException(keyStart, keyStart, $"Duplicate key {keyText}");
            }
        }

        /// <summary>
        ///     Takes the end of a collection into the collections that are keys, and checks the innermost key when it
        ///     is whole.
        /// </summary>
        /// <param name="end">The closing character of the collection.</param>
        private void EndCollection(char end)
        {
            if (_collectionKeys.Count == 0)
            {
                return;
            }

            // Only the innermost key can be whole: each key that holds it has at least one more collection open
            foreach (var collectionKey in _collectionKeys)
            {
                collectionKey.End(end);
            }

            if (!_collectionKeys.Peek().IsWhole)
            {
                return;
            }

            // The key is whole: it must not repeat an earlier collection key of its mapping
            var key = _collectionKeys.Pop();
            if (!key.Keys.AddCollection(key.Text))
            {
                throw new YamlException(key.Start, key.Start, $"Duplicate key {key.Text}");
            }
        }
    }

    /// <summary>
    ///     The keys seen so far in one mapping, and whether the next node of the mapping is a key.
    /// </summary>
    /// <remarks>
    ///     Not thread-safe; one instance serves one mapping of one read.
    /// </remarks>
    private sealed class MappingKeys
    {
        /// <summary>
        ///     The scalar keys seen so far.
        /// </summary>
        private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

        /// <summary>
        ///     The collection keys seen so far, as the text that describes what each holds.
        /// </summary>
        private readonly HashSet<string> _collectionKeys = new(StringComparer.Ordinal);

        /// <summary>
        ///     Whether the next node of the mapping is a key.
        /// </summary>
        private bool _nextIsKey = true;

        /// <summary>
        ///     Takes the next node of the mapping and tells whether it is a key.
        /// </summary>
        /// <returns><see langword="true" /> when the node is a key; <see langword="false" /> when it is a value.</returns>
        public bool NextIsKey()
        {
            var isKey = _nextIsKey;
            _nextIsKey = !_nextIsKey;
            return isKey;
        }

        /// <summary>
        ///     Records a scalar key.
        /// </summary>
        /// <param name="key">The text of the key.</param>
        /// <returns><see langword="true" /> when the key is new; <see langword="false" /> when the mapping has it already.</returns>
        public bool Add(string key) => _keys.Add(key);

        /// <summary>
        ///     Records a key that is a sequence or a mapping.
        /// </summary>
        /// <param name="description">The text that describes what the key holds.</param>
        /// <returns><see langword="true" /> when the key is new; <see langword="false" /> when the mapping has it already.</returns>
        public bool AddCollection(string description) => _collectionKeys.Add(description);
    }

    /// <summary>
    ///     A sequence or a mapping that is read as a key of a mapping, described by what it holds.
    /// </summary>
    /// <remarks>
    ///     Not thread-safe; one instance serves one key of one read.
    /// </remarks>
    private sealed class CollectionKey
    {
        /// <summary>
        ///     The text that describes what the key holds.
        /// </summary>
        private readonly StringBuilder _text = new();

        /// <summary>
        ///     The number of collections of the key that are still open.
        /// </summary>
        private int _depth;

        /// <summary>
        ///     Initializes a new instance of the <see cref="CollectionKey" /> class.
        /// </summary>
        /// <param name="keys">The key set of the mapping that holds the key.</param>
        /// <param name="start">Where the key starts.</param>
        public CollectionKey(MappingKeys keys, Mark start)
        {
            Keys = keys;
            Start = start;
        }

        /// <summary>
        ///     Gets the key set of the mapping that holds the key.
        /// </summary>
        public MappingKeys Keys { get; }

        /// <summary>
        ///     Gets where the key starts.
        /// </summary>
        public Mark Start { get; }

        /// <summary>
        ///     Gets the text that describes what the key holds.
        /// </summary>
        /// <remarks>
        ///     Every scalar is quoted, with the quote and the backslash escaped, so two keys that hold different
        ///     nodes never have the same text.
        /// </remarks>
        public string Text => _text.ToString();

        /// <summary>
        ///     Gets a value indicating whether every collection of the key has been closed.
        /// </summary>
        public bool IsWhole => _depth == 0;

        /// <summary>
        ///     Takes a node of the key into its description.
        /// </summary>
        /// <param name="node">The event of the node. Must not be null.</param>
        /// <param name="aliasedText">The text of the scalar that an alias stands for; null for another node.</param>
        public void Append(ParsingEvent node, string? aliasedText)
        {
            switch (node)
            {
                case MappingStart:
                    _depth++;
                    _text.Append('{');
                    break;

                case SequenceStart:
                    _depth++;
                    _text.Append('[');
                    break;

                case Scalar scalar:
                    AppendQuoted(scalar.Value);
                    break;

                case AnchorAlias when aliasedText is not null:
                    AppendQuoted(aliasedText);
                    break;

                case AnchorAlias alias:
                    _text.Append('*');
                    AppendQuoted(alias.Value);
                    break;
            }
        }

        /// <summary>
        ///     Takes the end of a collection of the key into its description.
        /// </summary>
        /// <param name="end">The closing character of the collection.</param>
        public void End(char end)
        {
            _text.Append(end);
            _depth--;
        }

        /// <summary>
        ///     Takes a text into the description as a quoted string.
        /// </summary>
        /// <param name="value">The text.</param>
        private void AppendQuoted(string value)
        {
            _text.Append('"')
                .Append(value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal))
                .Append('"');
        }
    }
}
