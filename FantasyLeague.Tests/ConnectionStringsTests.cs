using FantasyLeague.Web.Data;

namespace FantasyLeague.Tests;

public class ConnectionStringsTests
{
    [Fact]
    public void Url_is_converted_to_npgsql_format()
    {
        var result = ConnectionStrings.Normalize("postgresql://bob:s3cret@ep-cool.neon.tech/fantasydb?sslmode=require");
        Assert.Contains("Host=ep-cool.neon.tech", result);
        Assert.Contains("Username=bob", result);
        Assert.Contains("Database=fantasydb", result);
    }

    [Fact]
    public void Normal_connection_string_is_unchanged()
    {
        const string raw = "Host=localhost;Database=x;Username=u;Password=p";
        Assert.Equal(raw, ConnectionStrings.Normalize(raw));
    }
}
