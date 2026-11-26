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

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Service.Repository.CaseWorkflowFormValidator.Interfaces;
using log4net.Core;
using Npgsql;

namespace Jube.Test.Service.Repository.CaseWorkflowFormValidator.Models
{
    internal sealed class FormValidatorEngineFakeSql(bool answer, Exception? failure = null) : IFormSqlRunner
    {
        public FormValidatorEngineFakeSql(Exception failure) : this(false, failure)
        {
        }

        public IReadOnlyDictionary<string, object> Parameters { get; private set; } =
            new Dictionary<string, object>();

        public Task<bool> PassesAsync(string sql, IReadOnlyDictionary<string, object> parameters,
            CancellationToken token)
        {
            Parameters = parameters;

            return failure != null ? Task.FromException<bool>(failure) : Task.FromResult(answer);
        }
    }
}
