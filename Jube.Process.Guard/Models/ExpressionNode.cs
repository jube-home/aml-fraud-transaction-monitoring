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

// ReSharper disable MemberCanBePrivate.Global

namespace Jube.Process.Guard.Models
{
    public sealed class ExpressionNode(ExpressionNodeKind kind, string value, params ExpressionNode[] children)
        : IEquatable<ExpressionNode>
    {
        public ExpressionNodeKind Kind { get; } = kind;
        public string Value { get; } = value;
        public IReadOnlyList<ExpressionNode> Children { get; } = children;

        public bool Equals(ExpressionNode? other)
        {
            return other is not null && other.Kind == Kind && other.Value == Value
                   && other.Children.SequenceEqual(Children);
        }

        public IEnumerable<string> Variables()
        {
            if (Kind == ExpressionNodeKind.Variable)
            {
                yield return Value;
            }

            foreach (var variable in Children.SelectMany(child => child.Variables()))
            {
                yield return variable;
            }
        }

        public override bool Equals(object? obj)
        {
            return Equals(obj as ExpressionNode);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Kind, Value, Children.Count);
        }
    }
}
