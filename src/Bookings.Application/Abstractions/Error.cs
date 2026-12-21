using System;
using System.Collections.Generic;
using System.Text;

namespace Bookings.Application.Abstractions
{
    public record Error(string Code, string Name)
    {

        public static Error None = new(string.Empty, string.Empty);
        public static Error NullValue = new("Error.NullValue", "Un valor Null fue ingresado");

    }
}
