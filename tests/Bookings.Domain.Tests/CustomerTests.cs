using Bookings.Domain;
using Bookings.Domain.Common;

namespace Bookings.Domain.Tests;

public class CustomerTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("sin-arroba")]
    [InlineData("a@b")]
    [InlineData("Ana <ana@example.com>")]
    public void Email_ConFormatoInvalido_LanzaDomainException(string value)
    {
        var ex = Assert.Throws<DomainException>(() => new Email(value));

        Assert.Equal("booking.invalid_email", ex.Code);
    }

    [Fact]
    public void Email_ConFormatoValido_SeConservaRecortado()
    {
        Assert.Equal("ana@example.com", new Email(" ana@example.com ").Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Customer_SinNombre_LanzaDomainException(string name)
    {
        var ex = Assert.Throws<DomainException>(() => new Customer(name, new Email("ana@example.com")));

        Assert.Equal("booking.customer_name_required", ex.Code);
    }

    [Fact]
    public void Customer_NombreDe100Caracteres_EsValidoYDe101No()
    {
        var email = new Email("ana@example.com");

        Assert.Equal(100, new Customer(new string('a', 100), email).Name.Length);
        var ex = Assert.Throws<DomainException>(() => new Customer(new string('a', 101), email));
        Assert.Equal("booking.customer_name_too_long", ex.Code);
    }
}
