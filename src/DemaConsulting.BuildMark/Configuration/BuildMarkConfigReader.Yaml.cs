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

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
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
///         The input is strict YAML 1.2 with the Core schema, and nothing relaxed is accepted. The deserializer
///         reads only the first document, accepts a repeated key and does not look at tags, so the whole text is
///         first read as parsing events (no tree is built): that finds a syntax error, a second document (an
///         error, refused as soon as it starts), an alias of an anchor that was not defined earlier, a repeated key
///         in any mapping, a tag outside the Core schema, and a Core tag that does not match its value (for example
///         <c>!!int abc</c>). They are reported as <see cref="YamlException" /> with the position of the problem.
///         A YAML 1.1 merge key (<c>&lt;&lt;</c>) is an ordinary key, which the reader reports as an unsupported
///         key. The class holds no state and is thread-safe.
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
    ///     The prefix of the tags of the YAML Core schema (<c>!!str</c> and its siblings), the only tags a
    ///     configuration may carry.
    /// </summary>
    private const string CoreTagPrefix = "tag:yaml.org,2002:";

    /// <summary>
    ///     The tag of an explicit boolean.
    /// </summary>
    private const string BoolTag = CoreTagPrefix + "bool";

    /// <summary>
    ///     The tag of an explicit integer.
    /// </summary>
    private const string IntTag = CoreTagPrefix + "int";

    /// <summary>
    ///     Loads the document of the text.
    /// </summary>
    /// <remarks>
    ///     A syntax error anywhere in the text takes precedence over the other failures, because the whole text is
    ///     read before the document is used. Stateless and thread-safe.
    /// </remarks>
    /// <param name="yaml">The YAML text. Must not be null.</param>
    /// <returns>
    ///     The root node of the document, or null for an empty or comment-only text. A document that holds
    ///     only a marker (<c>---</c>) is an empty scalar.
    /// </returns>
    /// <exception cref="YamlException">
    ///     Thrown when the text is not valid YAML, is nested beyond <see cref="MaxNestingDepth" /> levels, expands
    ///     aliases beyond <see cref="MaxAliasExpansion" /> nodes, holds more than one document, repeats a key
    ///     within one mapping, or carries a tag outside the Core schema or one that does not match its value; the
    ///     exception carries the position of the problem.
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
    ///     The checks are made in the order of the text, so the first problem found is the one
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
    ///     Tells whether a text is a boolean of the Core schema: <c>true</c>, <c>True</c>, <c>TRUE</c>,
    ///     <c>false</c>, <c>False</c> or <c>FALSE</c>.
    /// </summary>
    /// <param name="text">The text of the scalar.</param>
    /// <returns><see langword="true" /> when the text is a Core boolean.</returns>
    private static bool IsCoreBool(string text) =>
        text is "true" or "True" or "TRUE" or "false" or "False" or "FALSE";

    /// <summary>
    ///     Gets the regular expression of an integer of the Core schema (decimal, octal <c>0o</c> or hex <c>0x</c>).
    /// </summary>
    /// <returns>The regular expression.</returns>
    [GeneratedRegex(@"\A([-+]?[0-9]+|0o[0-7]+|0x[0-9a-fA-F]+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex CoreInt();

    /// <summary>
    ///     Gets the regular expression of a float of the Core schema.
    /// </summary>
    /// <returns>The regular expression.</returns>
    [GeneratedRegex(@"\A([-+]?(\.[0-9]+|[0-9]+(\.[0-9]*)?)([eE][-+]?[0-9]+)?|[-+]?\.(inf|Inf|INF)|\.(nan|NaN|NAN))\z", RegexOptions.CultureInvariant)]
    private static partial Regex CoreFloat();

    /// <summary>
    ///     Gets the regular expression of a decimal integer of the Core schema.
    /// </summary>
    /// <returns>The regular expression.</returns>
    [GeneratedRegex(@"\A[-+]?[0-9]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex DecimalInt();

    /// <summary>
    ///     Reads a scalar as a boolean of the Core schema.
    /// </summary>
    /// <remarks>
    ///     The scalar is a boolean only when it is written plain, with no tag or with the
    ///     <c>!!bool</c> tag (the loader has already checked that the tag matches the value). A quoted scalar (even
    ///     with the <c>!!bool</c> tag), a scalar with another tag, a padded text, and every spelling that is not one
    ///     of the six of the Core schema (<c>yes</c>, <c>on</c>, <c>tRuE</c>) are not booleans. Stateless and
    ///     thread-safe.
    /// </remarks>
    /// <param name="node">The node.</param>
    /// <param name="value">The boolean, when the node is one.</param>
    /// <returns><see langword="true" /> when the node is a Core boolean.</returns>
    private static bool TryReadBool(YamlElement node, out bool value)
    {
        value = false;
        if (node is not YamlValue scalar || !IsCoreTyped(scalar.Scalar, BoolTag) || !IsCoreBool(TextOf(scalar)))
        {
            return false;
        }

        value = TextOf(scalar).StartsWith('t') || TextOf(scalar).StartsWith('T');
        return true;
    }

    /// <summary>
    ///     Reads a scalar as a decimal integer of the Core schema.
    /// </summary>
    /// <remarks>
    ///     The scalar is an integer only when it is written plain, with no tag or with the
    ///     <c>!!int</c> tag; a quoted scalar (even with the <c>!!int</c> tag), a padded text and a number that does
    ///     not fit are not. Stateless and thread-safe.
    /// </remarks>
    /// <param name="node">The node.</param>
    /// <param name="value">The integer, when the node is one.</param>
    /// <returns><see langword="true" /> when the node is a decimal Core integer that fits.</returns>
    private static bool TryReadInt(YamlElement node, out int value)
    {
        value = 0;
        if (node is not YamlValue yamlValue || !IsCoreTyped(yamlValue.Scalar, IntTag))
        {
            return false;
        }

        var text = TextOf(yamlValue);
        return DecimalInt().IsMatch(text)
               && int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    ///     Tells whether a scalar is written as a typed value of the Core schema: written plain, with no tag or with
    ///     the tag of the type. A quoted scalar is text, even when it carries the tag of the type.
    /// </summary>
    /// <param name="scalar">The scalar event.</param>
    /// <param name="typeTag">The tag of the type.</param>
    /// <returns><see langword="true" /> when the scalar may be read as the type.</returns>
    private static bool IsCoreTyped(Scalar scalar, string typeTag) =>
        scalar.Style == ScalarStyle.Plain
        && (string.IsNullOrEmpty(scalar.Tag) || scalar.Tag == typeTag);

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
    ///     Checks the parsing events of one text for a second document, an unknown alias, a repeated key and an
    ///     invalid tag.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         A second document is refused as soon as it starts, before its content is read. An alias is checked
    ///         against the anchors defined earlier. An alias is not a <see cref="NodeEvent" /> in SharpYaml, so it is
    ///         checked explicitly, and an alias used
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
        ///     The number of documents started so far.
        /// </summary>
        private int _documents;

        /// <summary>
        ///     Checks the next parsing event.
        /// </summary>
        /// <param name="current">The event. Must not be null.</param>
        /// <exception cref="YamlException">Thrown when the event is the first problem of the text.</exception>
        public void Check(ParsingEvent current)
        {
            // Only one document is allowed
            if (current is DocumentStart start)
            {
                if (++_documents > 1)
                {
                    throw new YamlException(start.Start, start.End, "Expected 'StreamEnd', got 'DocumentStart'");
                }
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
            // A tag must be one of the Core schema and must match what it tags
            if (current is NodeEvent { Tag: { Length: > 0 } tag } tagged)
            {
                CheckTag(tagged, tag);
            }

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
        ///     Checks the tag of a node: it must be a tag of the Core schema, and it must match the node it tags.
        /// </summary>
        /// <remarks>
        ///     A tag never converts a value: <c>!!int</c>, <c>!!float</c>, <c>!!bool</c> and <c>!!null</c> are
        ///     accepted only on a scalar that has the form of that type, <c>!!str</c> on any scalar, <c>!!seq</c>
        ///     on a sequence and <c>!!map</c> on a mapping.
        /// </remarks>
        /// <param name="node">The event of the node. Must not be null.</param>
        /// <param name="tag">The resolved tag of the node.</param>
        /// <exception cref="YamlException">Thrown when the tag is not valid for the node.</exception>
        private static void CheckTag(NodeEvent node, string tag)
        {
            var name = tag.StartsWith(CoreTagPrefix, StringComparison.Ordinal) ? tag[CoreTagPrefix.Length..] : null;
            var scalar = node as Scalar;
            bool? matches = name switch
            {
                "str" => scalar is not null,
                "null" => scalar is not null && scalar.Value is "" or "~" or "null" or "Null" or "NULL",
                "bool" => scalar is not null && IsCoreBool(scalar.Value),
                "int" => scalar is not null && CoreInt().IsMatch(scalar.Value),
                "float" => scalar is not null && CoreFloat().IsMatch(scalar.Value),
                "seq" => node is SequenceStart,
                "map" => node is MappingStart,
                _ => null,
            };

            // A tag outside the Core schema, or one that does not exist in it
            if (matches is null)
            {
                throw new YamlException(node.Start, node.End, $"Encountered an unresolved tag '{tag}'");
            }

            if (matches == false)
            {
                var found = scalar is not null ? $"the value '{scalar.Value}'" : "a collection";
                throw new YamlException(node.Start, node.End, $"The tag '{tag}' does not match {found}");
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
