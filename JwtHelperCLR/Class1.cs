using System;
using System.Text;
using System.Security.Cryptography;
using Microsoft.SqlServer.Server;
using System.Data.SqlTypes;
public class JwtHelper
{
    [SqlFunction]
    public static SqlString GenerateJWT(SqlString partnerId, SqlString secretKey)
    {
        string headerJson = "{\"alg\":\"HS256\",\"typ\":\"JWT\"}";
        long iat = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        string payloadJson = "{\"partnerId\":\"" + partnerId.Value + "\",\"iat\":" + iat + "}";

        string headerEncoded = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        string payloadEncoded = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));

        string toSign = headerEncoded + "." + payloadEncoded;

        var hmac = new HMACSHA256(Encoding.ASCII.GetBytes(secretKey.Value));
        byte[] sigBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(toSign));

        string sigB64 = Convert.ToBase64String(sigBytes);
        string sigUrl = Base64UrlEncode(sigBytes);
        return new SqlString(toSign + "." + sigUrl);
//        return new SqlString((toSign + "." + sigUrl).Trim());  // ✅ return token bersih
    }

    private static string Base64UrlEncode(byte[] input)
    {
        return Convert.ToBase64String(input)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }


    [SqlFunction]
    public static SqlString GenerateJWT_Debug(SqlString partnerId, SqlString secretKey)
    {
        string headerJson = "{\"alg\":\"HS256\",\"typ\":\"JWT\"}";
        long iat = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        string payloadJson = "{\"partnerId\":\"" + partnerId.Value + "\",\"iat\":" + iat + "}";

        string headerEncoded = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        string payloadEncoded = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));

        string toSign = headerEncoded + "." + payloadEncoded;

        var hmac = new HMACSHA256(Encoding.ASCII.GetBytes(secretKey.Value));
        byte[] sigBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(toSign));

        string sigB64 = Convert.ToBase64String(sigBytes);
        string sigUrl = Base64UrlEncode(sigBytes);

        return new SqlString(toSign + "." + sigUrl);
    }

}
