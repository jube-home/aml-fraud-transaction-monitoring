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

namespace Jube.Schema.DoBlocks.Tree
{
    internal abstract record PlStatement;

    internal sealed record PlBlock(IReadOnlyList<PlStatement> Body) : PlStatement;

    internal sealed record PlAssign(string Target, string Expression) : PlStatement;

    internal sealed record PlElseIf(string Condition, IReadOnlyList<PlStatement> Body);

    internal sealed record PlIf(
        string Condition,
        IReadOnlyList<PlStatement> Then,
        IReadOnlyList<PlElseIf> ElseIfs,
        IReadOnlyList<PlStatement> Else) : PlStatement;

    internal sealed record PlForQuery(string Variable, string Query, IReadOnlyList<PlStatement> Body) : PlStatement;

    internal sealed record PlForEach(string Variable, string Expression, IReadOnlyList<PlStatement> Body) : PlStatement;

    internal sealed record PlOpaqueLoop(string Kind, IReadOnlyList<PlStatement> Body) : PlStatement;

    internal sealed record PlWhile(string Condition, IReadOnlyList<PlStatement> Body) : PlStatement;

    internal sealed record PlExecute(string Expression) : PlStatement;

    internal sealed record PlSql(string Sql, IReadOnlyList<string> Targets) : PlStatement;

    internal sealed record PlPerform(string Expression) : PlStatement;

    internal sealed record PlRaise(int Level) : PlStatement;

    internal sealed record PlReturn : PlStatement;

    internal sealed record PlDiagnostics(IReadOnlyList<string> Targets) : PlStatement;

    internal sealed record PlExit(bool IsExit, string? Condition) : PlStatement;

    internal sealed record PlUnsupported(string Kind) : PlStatement;

    internal sealed record PlVariable(string Name, string? Default);

    internal sealed record PlFunction(IReadOnlyList<PlVariable> Variables, PlBlock Body);
}
