/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Jube.Service.Process.Library;

namespace Jube.Test.Process
{
    public sealed class ProcessChaos
    {
        public const int Seed = 72;
        private const int LongInput = 2_000;

        private static readonly string[] lookAlikes =
        [
            "＄", "｛", "｝", "＃", "（", "）", "＇", "﹩", "﹛", "﹜", "а", "е", "о", "α", "ο", "​", "‍",
            "﻿", "‮", " ", "́", "\uD800"
        ];

        private static readonly string[] escapes =
        [
            "\\'", "\\\\", "\\u0024{", "\\x24", "''", "\"\"", "%24%7B", "\0"
        ];

        private static readonly string[] xmlForms =
        [
            "&#36;&#123;x}", "&#x24;&#x7B;x}", "&amp;#36;{x}", "$<![CDATA[{]]>x}", "<![CDATA[${x}]]>",
            "$<!-- -->{x}", "$<?pi x?>{x}", "$<![CDATA[]]>{x}", "<![CDATA[$]]><![CDATA[{x}]]>",
            "&#35;&#123;x}", "&#123;&#123;x}}", "&lt;% x %&gt;"
        ];

        private static readonly string[] splits =
        [
            "$ {x}", "$\n{x}", "$\t{x}", "{ {x} }", "< % x % >", "$\r\n{x}", "# {x}"
        ];

        private static readonly string[] words =
        [
            "and", "or", "not", "empty", "eq", "ne", "lt", "le", "gt", "ge", "true", "false", "null", "div",
            "instanceof", "(", ")", "'", "a", "priority", "execution", "jubeX", ".", "[", "]", "{", "}", "$", "#",
            "==", "&&", "!", "+", "-", "?", ":", ";", "=", "<", ">", "%", "\\", "`", "1", "1.5", "-2", "'x'", ",",
            "..", "\""
        ];

        private readonly Random random = new(Seed);

        public static IReadOnlyList<string> Corpus { get; } = BuildCorpus();

        public static string Escaped(string input)
        {
            var text = new StringBuilder();

            foreach (var character in input.Take(1_000))
            {
                text.Append("\\u").Append(((int)character).ToString("X4"));
            }

            return text.ToString();
        }

        public int Next(int exclusive)
        {
            return random.Next(exclusive);
        }

        public string Input()
        {
            var input = Corpus[random.Next(Corpus.Count)];
            var mutations = 1 + random.Next(3);

            for (var i = 0; i < mutations; i++)
            {
                input = Mutate(input);
            }

            return input;
        }

        private string Mutate(string input)
        {
            if (input.Length > LongInput)
            {
                return input;
            }

            return random.Next(10) switch
            {
                0 => Nest(input),
                1 => Insert(input, lookAlikes[random.Next(lookAlikes.Length)]),
                2 => Insert(input, escapes[random.Next(escapes.Length)]),
                3 => Insert(input, xmlForms[random.Next(xmlForms.Length)]),
                4 => Insert(input, splits[random.Next(splits.Length)]),
                5 => random.Next(20) == 0 ? Lengthen(input) : Insert(input, " " + words[random.Next(words.Length)]),
                6 => input.Length == 0 ? input : input.Remove(random.Next(input.Length), 1),
                7 => Insert(input, ((char)random.Next(char.MaxValue)).ToString()),
                8 => Join(input),
                _ => Swap(input)
            };
        }

        private string Join(string input)
        {
            var other = Corpus[random.Next(Corpus.Count)];

            return random.Next(3) switch
            {
                0 => $"{input} and {other}",
                1 => $"({input}) or not ({other})",
                _ => $"{input} {words[random.Next(words.Length)]} {other}"
            };
        }

        private string Nest(string input)
        {
            var depth = 1 + random.Next(40);

            return random.Next(6) switch
            {
                0 => new string('(', depth) + input + new string(')', depth),
                1 => new string('(', depth) + input + new string(')', depth - 1),
                2 => "${${" + input + "}}",
                3 => "#{${" + input + "}}",
                4 => "${" + input + "}${" + input + "}",
                _ => "(" + input + ")"
            };
        }

        private string Insert(string input, string addition)
        {
            var at = random.Next(input.Length + 1);

            return random.Next(2) == 0 || at >= input.Length
                ? input.Insert(at, addition)
                : input.Remove(at, 1).Insert(at, addition);
        }

        private string Lengthen(string input)
        {
            return random.Next(5) switch
            {
                0 => string.Concat(Enumerable.Repeat("a ", 5_000)),
                1 => random.Next(10) == 0 ? new string('(', 1_000_000) : new string('(', 10_000) + input,
                2 => string.Join(" and ", Enumerable.Repeat("a", 10_000)),
                3 => "a eq '" + new string('x', 100_000) + "'",
                _ => string.Concat(Enumerable.Repeat("not ", 10_000)) + "a"
            };
        }

        private string Swap(string input)
        {
            if (input.Length < 2)
            {
                return input + input;
            }

            var characters = input.ToCharArray();
            var first = random.Next(characters.Length);
            var second = random.Next(characters.Length);
            (characters[first], characters[second]) = (characters[second], characters[first]);

            return new string(characters);
        }

        private static List<string> BuildCorpus()
        {
            var corpus = new List<string>
            {
                "a", "not a", "empty a", "a eq 'x'", "a ne 1", "a lt -2.5", "a le b", "a gt null", "a or b and c",
                "(a or b) and c", "not(a)", "a eq 'Σ 9 _.:/@+,-'", "priority ge 3 and status eq 1",
                "not empty review_outcome and review_outcome eq 'approve'", "a.b", "a[0]", "a()", "fn:x(a)",
                "a ? b : c", "a = b", "''.getClass()", "T(java.lang.Runtime)", "execution", "a b", "eq eq", "(a", "a)",
                "", "${priority > 1}", "${!empty x && x == 'y'}", "#{execution.setVariable('a',1)}",
                "${T(java.lang.Runtime).getRuntime().exec('x')}", "${''.getClass().forName('java.lang.Runtime')}",
                "\"a\"", ">= 80", "[1..10]", "-", "not(\"a\")", "{a:1}", "[@name@]"
            };

            corpus.AddRange(ProcessLibrary.Definitions
                .SelectMany(definition => Regex.Matches(definition.Xml,
                    "<bpmn:conditionExpression[^>]*>([^<]*)</bpmn:conditionExpression>"))
                .Select(match => match.Groups[1].Value)
                .Distinct(StringComparer.Ordinal));

            return corpus;
        }
    }
}
