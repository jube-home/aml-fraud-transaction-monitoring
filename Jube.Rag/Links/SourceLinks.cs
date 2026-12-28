/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Text;

namespace Jube.Rag.Links
{
    public sealed record SourceLinks(string? CodeUrlBase, string? DocsUrlBase, string DocsRoot)
    {
        public static readonly SourceLinks None = new(null, null, "docs");

        public string? ForCode(string relativePath) => Combine(CodeUrlBase, relativePath);

        public string? ForDoc(string relativePath, string? anchorHeading)
        {
            var prefix = DocsRoot.Trim('/') + "/";
            if (DocsUrlBase is null || !relativePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return ForCode(relativePath);
            }

            var sitePath = relativePath[prefix.Length..];
            foreach (var ext in new[] { ".markdown", ".md" })
            {
                if (!sitePath.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // codeql[cs/string-concatenation-in-loop]
                sitePath = sitePath[..^ext.Length] + ".html";
                break;
            }

            var url = Combine(DocsUrlBase, sitePath);
            if (url is null)
            {
                return null;
            }

            var slug = Slug(anchorHeading);
            return slug is null ? url : $"{url}#{slug}";
        }

        public static string? Slug(string? headingText)
        {
            if (string.IsNullOrWhiteSpace(headingText))
            {
                return null;
            }

            var sb = new StringBuilder(headingText.Length);
            foreach (var ch in headingText.Trim().ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(ch) || ch == '-' || ch == '_')
                {
                    sb.Append(ch);
                }
                else if (char.IsWhiteSpace(ch))
                {
                    sb.Append('-');
                }
            }

            var slug = sb.ToString().Trim('-');
            return slug.Length == 0 ? null : slug;
        }

        private static string? Combine(string? urlBase, string relativePath)
        {
            if (string.IsNullOrWhiteSpace(urlBase) || string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            var segments = relativePath.Replace('\\', '/')
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Select(Uri.EscapeDataString);

            return $"{urlBase.TrimEnd('/')}/{string.Join('/', segments)}";
        }
    }
}