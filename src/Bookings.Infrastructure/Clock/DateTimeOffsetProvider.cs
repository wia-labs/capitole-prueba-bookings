using Bookings.Application.Abstractions.Clock;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bookings.Infrastructure.Clock
{

    internal sealed class DateTimeOffsetProvider : IDateTimeOffsetProvider
    {
        public DateTimeOffset currentTime => DateTimeOffset.UtcNow;
    }

}