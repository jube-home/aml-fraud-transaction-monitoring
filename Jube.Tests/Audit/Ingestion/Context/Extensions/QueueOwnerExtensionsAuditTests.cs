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
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.RespMessageQueue.Models;
using Xunit;
using EngineContext = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Ingestion.Context.Extensions
{
    [Trait("Category", "Unit")]
    public sealed class QueueOwnerExtensionsAuditTests
    {
        private static EngineContext ContextOf(int tenant, Guid guid)
        {
            return new EngineContext
            {
                EntityAnalysisModel = new EntityAnalysisModel { Instance = { TenantRegistryId = tenant, Guid = guid } }
            };
        }

        [Fact]
        public void TheOwnerCombinesTheTenantAndTheModelGuidSoTheSameGuidInAnotherTenantIsAnotherOwner()
        {
            var guid = Guid.NewGuid();

            ContextOf(7, guid).QueueOwner().Should().Be(new RespMessageQueueOwner(7, guid));
            ContextOf(8, guid).QueueOwner().Should().NotBe(ContextOf(7, guid).QueueOwner());
        }
    }
}
