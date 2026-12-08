using System;
using System.Collections.Generic;
using System.Text;

namespace Bookings.Application.Abstractions.Clock
{
    public interface IDateTimeOffsetProvider
    {
        DateTimeOffset currentTime { get; }
    }
}
