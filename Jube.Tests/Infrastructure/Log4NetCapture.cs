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
using log4net;
using log4net.Appender;
using log4net.Core;
using log4net.Repository.Hierarchy;

namespace Jube.Test.Infrastructure
{
    public sealed class Log4NetCapture : IDisposable
    {
        private readonly MemoryAppender appender = new();
        private readonly Logger logger;
        private readonly Level? originalLevel;

        public Log4NetCapture(Type loggerType, Level? level = null)
        {
            var repository = (Hierarchy)LogManager.GetRepository(loggerType.Assembly);

            logger = (Logger)repository.GetLogger(loggerType.FullName!);
            originalLevel = logger.Level;
            logger.Level = level ?? Level.All;
            logger.AddAppender(appender);
        }

        public IReadOnlyList<LoggingEvent> Events => appender.GetEvents().ToList();

        public IReadOnlyList<LoggingEvent> At(Level level)
        {
            return Events.Where(e => e.Level == level).ToList();
        }

        public void Dispose()
        {
            logger.RemoveAppender(appender);
            logger.Level = originalLevel;
        }
    }
}
