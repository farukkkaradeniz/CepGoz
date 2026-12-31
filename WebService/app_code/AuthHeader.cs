using System.Web.Services.Protocols;

public class AuthHeader : SoapHeader {
    public int UserId;
    public string Token;
}
