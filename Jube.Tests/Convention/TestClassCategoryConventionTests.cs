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
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class TestClassCategoryConventionTests
    {
        private static bool IsCategory(CustomAttributeData data)
        {
            return data.AttributeType.Name == "TraitAttribute"
                   && data.ConstructorArguments.Count == 2
                   && Equals(data.ConstructorArguments[0].Value, "Category");
        }

        private static bool CarriesCategory(Type type)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                if (current.GetCustomAttributesData().Any(IsCategory))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsTest(MethodInfo method)
        {
            return method.GetCustomAttributesData().Any(a =>
            {
                for (var type = a.AttributeType; type != null; type = type.BaseType)
                {
                    if (type.Name is "FactAttribute")
                    {
                        return true;
                    }
                }

                return false;
            });
        }

        [Fact]
        public void EveryTestClassCarriesACategoryTraitSoTheContinuousIntegrationFilterRunsIt()
        {
            var offenders = new List<string>();

            foreach (var type in typeof(TestClassCategoryConventionTests).Assembly.GetTypes()
                         .Where(w => w is { IsClass: true, IsAbstract: false }))
            {
                var tests = type.GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(IsTest).ToList();

                if (tests.Count == 0 || CarriesCategory(type))
                {
                    continue;
                }

                if (tests.All(a => a.GetCustomAttributesData().Any(IsCategory)))
                {
                    continue;
                }

                offenders.Add(type.FullName ?? type.Name);
            }

            offenders.Should().BeEmpty(
                "a test class with no Category trait is matched by no workflow filter and never runs in any gate; "
                + "tag it Unit when it needs no database, Redis or network, otherwise Service");
        }
    }
}
