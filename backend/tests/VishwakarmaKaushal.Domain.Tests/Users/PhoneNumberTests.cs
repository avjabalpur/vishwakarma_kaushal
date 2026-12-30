using VishwakarmaKaushal.Domain.Users;

namespace VishwakarmaKaushal.Domain.Tests.Users;

public sealed class PhoneNumberTests
{
    [Theory]
    [InlineData("9876543210")]
    [InlineData("98765 43210")]
    [InlineData("+91 98765-43210")]
    [InlineData("09876543210")]
    [InlineData("919876543210")]
    [InlineData("(+91) 98765.43210")]
    public void Every_way_people_type_a_number_gives_the_same_number(string input) =>
        Assert.Equal("+919876543210", PhoneNumber.Parse(input).Value.E164);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_number_is_required(string? input) =>
        Assert.Equal(PhoneErrors.Required, PhoneNumber.Parse(input).Error);

    [Theory]
    [InlineData("5876543210")]      // Indian mobile numbers start with 6-9
    [InlineData("987654321")]       // too short
    [InlineData("98765432101")]     // 11 digits without a leading 0
    [InlineData("449876543210")]    // another country
    [InlineData("98765x3210")]
    [InlineData("९८७६५४३२१०")]      // Devanagari digits
    public void Anything_else_is_invalid(string input) =>
        Assert.Equal(PhoneErrors.Invalid, PhoneNumber.Parse(input).Error);

    [Fact]
    public void Printing_a_number_hides_its_middle_digits()
    {
        var phone = PhoneNumber.Parse("9876543210").Value;

        Assert.Equal("+91 98******10", phone.Masked);
        Assert.Equal(phone.Masked, phone.ToString());
    }

    [Fact]
    public void A_damaged_stored_number_throws() => Assert.Throws<ArgumentException>(() => PhoneNumber.FromE164("+91123"));
}
