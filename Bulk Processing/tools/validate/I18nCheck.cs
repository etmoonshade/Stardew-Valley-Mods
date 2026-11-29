using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace BulkProcessing.Tools
{
    /// <summary>
    /// The translation file against the lookups in the mod's own source.
    /// </summary>
    /// <remarks>
    /// This checks STRUCTURE and never wording. The text is the author's to rewrite at any
    /// time, so nothing here looks at what a string says - only at which keys exist and
    /// which {{tokens}} are supplied for them. The one thing a player must never see is a
    /// literal "{{days}}" where a number should be, and that is what this is for.
    ///
    /// Three strings reached the test machine as hard-coded English because the key they
    /// were looked up under did not exist, so the C# fallback was the only version there
    /// was and nothing said so. Two of those fallbacks had a live number baked into them,
    /// which would have frozen that number the moment a translator added the key. Both
    /// shapes are caught here now.
    ///
    /// It reads the source rather than the built mod, so it only runs when pointed at the
    /// source tree. That is the mirror image of the API visibility check, which only runs
    /// when pointed at a built folder - between them, the two ways of invoking the
    /// validator are each covered by one check the other cannot do.
    /// </remarks>
    internal static class I18nCheck
    {
        /// <summary>The methods that take a translation key as an argument.</summary>
        /// <remarks>
        /// A call to one of these whose key argument looks like a string but cannot be
        /// classified is a FAILURE, not a silent skip. That is what stops this check
        /// quietly rotting: change the shape of a call site and it says so, rather than
        /// matching nothing and reporting success.
        /// </remarks>
        private static readonly string[] LookupMethods = { "Line", "Note", "Get", "Lookup" };

        /*********
        ** Public methods
        *********/
        /// <summary>Run the checks, or report that there was no source to read.</summary>
        /// <returns>False if the source tree was not there, in which case nothing ran.</returns>
        public static bool TryRun(string root, Action<bool, string> check, Action<bool, string> warn)
        {
            List<string> files = SourceFiles(root);
            if (files.Count == 0)
                return false;

            string i18nPath = Path.Combine(root, "i18n", "default.json");
            if (!File.Exists(i18nPath))
            {
                check(false, $"there is source under {root} but no i18n/default.json beside it");
                return true;
            }

            Dictionary<string, string> have;
            try
            {
                have = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(i18nPath))
                       ?? new Dictionary<string, string>();
            }
            catch (Exception ex)
            {
                check(false, $"i18n/default.json could not be read: {ex.Message}");
                return true;
            }

            var literals = new Dictionary<string, Site>(StringComparer.Ordinal);
            var shapes = new List<Shape>();

            foreach (string file in files)
                Scan(file, literals, shapes, check);

            CheckLiterals(literals, have, check, warn);
            CheckShapes(shapes, have, check, warn);
            CheckNothingOrphaned(literals, shapes, have, check);

            return true;
        }

        /*********
        ** Checks
        *********/
        /// <summary>Every key named outright: it must exist, and its tokens must line up.</summary>
        private static void CheckLiterals(
            Dictionary<string, Site> literals,
            Dictionary<string, string> have,
            Action<bool, string> check,
            Action<bool, string> warn)
        {
            foreach (KeyValuePair<string, Site> pair in literals.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                string key = pair.Key;
                Site site = pair.Value;

                if (!have.TryGetValue(key, out string value))
                {
                    check(false,
                        $"{site.Where}: '{key}' is looked up but is not in i18n/default.json, "
                        + "so the English fallback in the C# is the only version of it");
                    continue;
                }

                check(true, $"'{key}' exists");
                CompareTokens(key, value, site, check, warn);
            }
        }

        /// <summary>
        /// Keys built at runtime, like machine.&lt;Id&gt;.name: whatever they matched has to
        /// hold up too.
        /// </summary>
        /// <remarks>
        /// Nothing here requires a shape to match anything. A content pack's machine brings
        /// its own translations, and this mod's i18n is not expected to name it.
        /// </remarks>
        private static void CheckShapes(
            List<Shape> shapes,
            Dictionary<string, string> have,
            Action<bool, string> check,
            Action<bool, string> warn)
        {
            foreach (Shape shape in shapes.OrderBy(s => s.Pattern, StringComparer.Ordinal))
            {
                // A prefix standing for a SET of keys - the enum values - should be covering
                // several. One match means it has decayed into a roundabout way of naming a
                // single key, which costs that key its own checks.
                if (shape.IsPrefix)
                {
                    int matched = have.Keys.Count(shape.Matches);
                    warn(matched >= 2,
                        $"{shape.Where}: the prefix '{shape.Pattern}' matches {matched} key(s); a prefix is for a "
                        + "set of them, so one match means the key would be better named outright");
                }

                if (shape.Tokens == null)
                    continue;

                foreach (KeyValuePair<string, string> pair in have.Where(p => shape.Matches(p.Key))
                                                                  .OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    CompareTokens(pair.Key, pair.Value, new Site(shape.Where, shape.Tokens), check, warn);
                }
            }
        }

        /// <summary>
        /// A token the string uses and nothing fills is a failure; a token supplied and not
        /// used is a warning.
        /// </summary>
        /// <remarks>
        /// Not symmetrical, because the two mistakes do not cost the same. A string asking
        /// for {{foo}} that nothing supplies puts literal braces in front of the player. A
        /// string ignoring a token it was handed only throws a live value away, which is
        /// usually a mistake and is occasionally the point, so it is worth saying rather
        /// than worth refusing.
        /// </remarks>
        private static void CompareTokens(
            string key,
            string value,
            Site site,
            Action<bool, string> check,
            Action<bool, string> warn)
        {
            if (site.Tokens == null)
                return;

            var used = new HashSet<string>(Tokens(value), StringComparer.OrdinalIgnoreCase);
            var supplied = new HashSet<string>(site.Tokens, StringComparer.OrdinalIgnoreCase);

            foreach (string token in used.OrderBy(t => t, StringComparer.Ordinal))
            {
                check(supplied.Contains(token),
                    $"{key}: uses {{{{{token}}}}}, which its call site in {site.Where} does not supply "
                    + "- the player would read the braces");
            }

            // Not "every supplied token is used" - that fires on a deliberate choice. The
            // machine names are handed {{tier}} AND {{machine}} so a translation can put the
            // machine word in a token where English writes it into the string, and warning
            // on the unused one would mean fourteen warnings on every run forever.
            //
            // Using NONE of them is the real signal, and it is the shape of the bug this
            // was written for: a string that was handed a live figure and quotes none of it.
            if (supplied.Count > 0)
            {
                warn(used.Overlaps(supplied),
                    $"{key}: {site.Where} supplies {Join(supplied)} and the string uses none of it, "
                    + "so a live value is not reaching the player");
            }

            // machine.tiered is the one exception to the paragraph above, and it is a hard
            // check rather than a warning. It is SHARED BY ALL FOURTEEN MACHINES, so writing
            // a machine word into the string is never the deliberate choice that exempts a
            // per-machine key - it would name every machine the same thing. Dropping
            // {{tier}} does the same to the four tiers.
            //
            // Since 2026-11-29 it matters a second time: {{machine}} is what carries
            // vanilla's [LocalizedText ...] token into Data/BigCraftables, so a translation
            // that leaves it out throws away the only half of the item name the game
            // translates, in that language only, where nothing here would see it. That bug
            // cost item 120 in TESTING.md a full round of diagnosis in English first.
            if (key == "machine.tiered")
            {
                check(used.Contains("machine"),
                    "machine.tiered: does not use {{machine}}, so all fourteen machines would share "
                    + "one name and the part the game translates would be thrown away");
                check(used.Contains("tier"),
                    "machine.tiered: does not use {{tier}}, so all four tiers would read alike");
            }
        }

        /// <summary>Nothing in the file that no lookup can ever ask for.</summary>
        /// <remarks>
        /// An orphan is dead text. It is also how a key survives the thing that used to
        /// read it, which makes the file look more complete than it is - a translator would
        /// dutifully translate a string nobody will see.
        /// </remarks>
        private static void CheckNothingOrphaned(
            Dictionary<string, Site> literals,
            List<Shape> shapes,
            Dictionary<string, string> have,
            Action<bool, string> check)
        {
            foreach (string key in have.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                bool reached = literals.ContainsKey(key) || shapes.Any(shape => shape.Matches(key));
                check(reached, $"i18n/default.json has '{key}', which nothing looks up");
            }
        }

        /*********
        ** Reading the source
        *********/
        private static List<string> SourceFiles(string root)
        {
            var files = new List<string>();

            foreach (string folder in new[] { "Framework", "Api" })
            {
                string path = Path.Combine(root, folder);
                if (Directory.Exists(path))
                    files.AddRange(Directory.EnumerateFiles(path, "*.cs", SearchOption.AllDirectories));
            }

            string entry = Path.Combine(root, "ModEntry.cs");
            if (File.Exists(entry))
                files.Add(entry);

            return files.OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>Find every lookup in one file and classify its key.</summary>
        private static void Scan(
            string file,
            Dictionary<string, Site> literals,
            List<Shape> shapes,
            Action<bool, string> check)
        {
            string text = File.ReadAllText(file);
            string name = Path.GetFileName(file);

            foreach (string method in LookupMethods)
            {
                int at = 0;
                while (true)
                {
                    int found = text.IndexOf(method + "(", at, StringComparison.Ordinal);
                    if (found < 0)
                        break;

                    at = found + method.Length;

                    // Only a call to this method, not the tail of a longer name, and not
                    // its own declaration.
                    if (found > 0 && (char.IsLetterOrDigit(text[found - 1]) || text[found - 1] == '_'))
                        continue;
                    if (IsDeclaration(text, found))
                        continue;

                    List<string> args = Arguments(text, found + method.Length);
                    if (args == null)
                        continue;

                    // Lookup() takes the definition first, so its key is the second argument.
                    int keyAt = method == "Lookup" ? 1 : 0;
                    if (args.Count <= keyAt)
                        continue;

                    Classify(name, method, args, keyAt, literals, shapes, check);
                }
            }
        }

        /// <summary>Decide what kind of key a call site names, or fail saying it cannot.</summary>
        private static void Classify(
            string file,
            string method,
            List<string> args,
            int keyAt,
            Dictionary<string, Site> literals,
            List<Shape> shapes,
            Action<bool, string> check)
        {
            string key = args[keyAt].Trim();
            string where = $"{file} {method}(...)";

            // A key held in a variable means this is the helper the real call sites go
            // through, not a call site itself.
            if (!key.StartsWith("\"", StringComparison.Ordinal) && !key.StartsWith("$\"", StringComparison.Ordinal))
                return;

            List<string> tokens = TokensSupplied(args, keyAt);

            // "a.b.c" on its own, or concatenated with something computed.
            if (key.StartsWith("\"", StringComparison.Ordinal))
            {
                string literal = Literal(key);
                if (literal == null)
                {
                    check(false, $"{where}: cannot read the key out of {Short(key)}; this check needs updating");
                    return;
                }

                if (key.TrimEnd().EndsWith("\"", StringComparison.Ordinal) && !Concatenated(key))
                {
                    if (!literals.ContainsKey(literal))
                        literals[literal] = new Site(where, tokens);
                    return;
                }

                // A key glued together out of a literal and something computed only counts
                // as a prefix if the literal stops on a separator. Without this, writing
                // "config.difficulty" + ".stackNote" registers the prefix config.difficulty,
                // which then MATCHES the real key - so the key looks reached, the literal
                // check for it silently disappears, and the token check with it. That is
                // the one mutation this check failed when it was first written.
                if (!literal.EndsWith(".", StringComparison.Ordinal) || !literal.Contains('.'))
                {
                    check(false,
                        $"{where}: the key is built from {Short(key)}, whose literal part does not stop on a "
                        + "'.', so it cannot be told from a key named outright - write the key whole, or "
                        + "break it on a separator");
                    return;
                }

                shapes.Add(new Shape(literal + "*", where, tokens, isPrefix: true));
                return;
            }

            // $"machine.{definition.Id}.name" and friends.
            string prefix = InterpolationPrefix(key);
            string suffix = InterpolationSuffix(key);
            if (prefix == null)
            {
                check(false, $"{where}: cannot read the key out of {Short(key)}; this check needs updating");
                return;
            }

            shapes.Add(new Shape(prefix + "*" + suffix, where, tokens));
        }

        /// <summary>The member names of a `new { ... }` argument, or null if there is none.</summary>
        /// <remarks>
        /// Null means "this call site says nothing about tokens" and is not the same as an
        /// empty list, which means "this call site supplies none". A tokens argument built
        /// somewhere else - the machine descriptions assemble a dictionary - comes back
        /// null, and CheckTranslations covers those instead.
        /// </remarks>
        private static List<string> TokensSupplied(List<string> args, int keyAt)
        {
            for (int i = 0; i < args.Count; i++)
            {
                if (i == keyAt)
                    continue;

                string arg = args[i].Trim();
                if (arg == "null")
                    return new List<string>();

                if (!arg.StartsWith("new", StringComparison.Ordinal))
                    continue;

                int open = arg.IndexOf('{');
                int close = arg.LastIndexOf('}');
                if (open < 0 || close < open)
                    continue;

                var names = new List<string>();
                foreach (string member in Split(arg.Substring(open + 1, close - open - 1)))
                {
                    string trimmed = member.Trim();
                    if (trimmed.Length == 0)
                        continue;

                    int equals = trimmed.IndexOf('=');
                    names.Add((equals >= 0 ? trimmed.Substring(0, equals) : trimmed).Trim());
                }

                return names;
            }

            // A string fallback and nothing else: no tokens are offered.
            if (args.Count == keyAt + 2 && args[keyAt + 1].TrimStart().StartsWith("\"", StringComparison.Ordinal))
                return new List<string>();
            if (args.Count == keyAt + 1)
                return new List<string>();

            return null;
        }

        /*********
        ** Small parsers
        *********/
        /// <summary>Whether what follows is a method declaration rather than a call.</summary>
        private static bool IsDeclaration(string text, int at)
        {
            int back = at - 1;
            while (back >= 0 && text[back] == ' ')
                back--;

            // "private string Line(" - a type name sits before the method name, where a
            // call has a dot or an opening bracket.
            return back >= 0 && (char.IsLetterOrDigit(text[back]) || text[back] == '>');
        }

        /// <summary>The top-level arguments of a call, given the index of its open paren.</summary>
        private static List<string> Arguments(string text, int open)
        {
            while (open < text.Length && text[open] != '(')
                open++;
            if (open >= text.Length)
                return null;

            int depth = 0;
            int start = open + 1;
            var args = new List<string>();

            for (int i = open; i < text.Length; i++)
            {
                char c = text[i];

                if (c == '"')
                {
                    i = SkipString(text, i);
                    continue;
                }

                if (c == '(' || c == '{' || c == '[')
                {
                    depth++;
                    continue;
                }

                if (c == ')' || c == '}' || c == ']')
                {
                    depth--;
                    if (depth == 0)
                    {
                        args.Add(text.Substring(start, i - start));
                        return args;
                    }

                    continue;
                }

                if (c == ',' && depth == 1)
                {
                    args.Add(text.Substring(start, i - start));
                    start = i + 1;
                }
            }

            return null;
        }

        /// <summary>The index of the closing quote of the string starting at <paramref name="at"/>.</summary>
        private static int SkipString(string text, int at)
        {
            for (int i = at + 1; i < text.Length; i++)
            {
                if (text[i] == '\\')
                {
                    i++;
                    continue;
                }

                if (text[i] == '"')
                    return i;
            }

            return text.Length - 1;
        }

        /// <summary>Split on top-level commas.</summary>
        private static IEnumerable<string> Split(string text)
        {
            int depth = 0;
            int start = 0;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];

                if (c == '"')
                {
                    i = SkipString(text, i);
                    continue;
                }

                if (c == '(' || c == '{' || c == '[')
                    depth++;
                else if (c == ')' || c == '}' || c == ']')
                    depth--;
                else if (c == ',' && depth == 0)
                {
                    yield return text.Substring(start, i - start);
                    start = i + 1;
                }
            }

            yield return text.Substring(start);
        }

        /// <summary>The contents of the leading quoted literal.</summary>
        private static string Literal(string expression)
        {
            int close = SkipString(expression, 0);
            if (close <= 0)
                return null;

            string body = expression.Substring(1, close - 1);
            return body.Contains('\\') ? null : body;
        }

        /// <summary>Whether a quoted literal is joined to something computed.</summary>
        private static bool Concatenated(string expression)
        {
            int close = SkipString(expression, 0);
            return close < expression.Length - 1 && expression.Substring(close + 1).Contains('+');
        }

        private static string InterpolationPrefix(string expression)
        {
            int open = expression.IndexOf('{');
            if (open < 0 || !expression.StartsWith("$\"", StringComparison.Ordinal))
                return null;

            return expression.Substring(2, open - 2);
        }

        private static string InterpolationSuffix(string expression)
        {
            int close = expression.LastIndexOf('}');
            int quote = expression.LastIndexOf('"');
            if (close < 0 || quote <= close)
                return string.Empty;

            return expression.Substring(close + 1, quote - close - 1);
        }

        private static IEnumerable<string> Tokens(string text)
        {
            int at = 0;
            while (true)
            {
                int open = text.IndexOf("{{", at, StringComparison.Ordinal);
                if (open < 0)
                    yield break;

                int close = text.IndexOf("}}", open, StringComparison.Ordinal);
                if (close < 0)
                    yield break;

                yield return text.Substring(open + 2, close - open - 2).Trim();
                at = close + 2;
            }
        }

        private static string Join(IEnumerable<string> tokens)
        {
            return string.Join(", ", tokens.OrderBy(t => t, StringComparer.Ordinal).Select(t => "{{" + t + "}}"));
        }

        private static string Short(string expression)
        {
            string one = expression.Replace("\r", " ").Replace("\n", " ").Trim();
            return one.Length <= 60 ? one : one.Substring(0, 57) + "...";
        }

        /*********
        ** Nested types
        *********/
        /// <summary>One call site: where it is, and what it offers to fill in.</summary>
        private sealed class Site
        {
            public string Where { get; }

            /// <summary>Token names, or null when the call site builds them elsewhere.</summary>
            public List<string> Tokens { get; }

            public Site(string where, List<string> tokens)
            {
                this.Where = where;
                this.Tokens = tokens;
            }
        }

        /// <summary>A key built at runtime, as a prefix and suffix around one gap.</summary>
        private sealed class Shape
        {
            public string Pattern { get; }
            public string Where { get; }
            public List<string> Tokens { get; }

            private readonly string Prefix;
            private readonly string Suffix;

            /// <summary>Whether this came from a concatenation rather than an interpolation.</summary>
            public bool IsPrefix { get; }

            public Shape(string pattern, string where, List<string> tokens, bool isPrefix = false)
            {
                this.Pattern = pattern;
                this.Where = where;
                this.Tokens = tokens;
                this.IsPrefix = isPrefix;

                int star = pattern.IndexOf('*');
                this.Prefix = pattern.Substring(0, star);
                this.Suffix = pattern.Substring(star + 1);
            }

            public bool Matches(string key)
            {
                return key.Length > this.Prefix.Length + this.Suffix.Length
                       && key.StartsWith(this.Prefix, StringComparison.OrdinalIgnoreCase)
                       && key.EndsWith(this.Suffix, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
