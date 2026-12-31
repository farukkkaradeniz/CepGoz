using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Services;
using System.Web.Services.Protocols;
using DataSetTableAdapters;
using System.Data.Sql;
using System.Data;
using System.Collections;
using System.Security.Cryptography;


/// <summary>
/// Summary description for WebService1
/// </summary>
[WebService(Namespace = "http://tempuri.org/")]
[WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
// To allow this Web Service to be called from script, using ASP.NET AJAX, uncomment the following line. 
// [System.Web.Script.Services.ScriptService]
public class WebService1 : System.Web.Services.WebService {
    private static int rainRate=0;
    private DataSetTableAdapters.NotificationManagerTableAdapter nmTableAdapter = new NotificationManagerTableAdapter();
    private static Dictionary<string, SessionInfo> sessions = new Dictionary<string, SessionInfo>();
    private static object sessionLock = new object();
    private const int SessionHours = 12;
    public AuthHeader Authentication;
    public WebService1 () {
        
        //Uncomment the following line if using designed components 
        //InitializeComponent(); 
    }

    private class SessionInfo {
        public int UserId;
        public DateTime ExpiresUtc;
    }

    private static SoapException Unauthorized() {
        return new SoapException("Authentication required.", SoapException.ClientFaultCode);
    }

    private static SoapException Forbidden() {
        return new SoapException("Forbidden.", SoapException.ClientFaultCode);
    }

    private static void PruneExpired_NoLock() {
        List<string> expired = new List<string>();
        foreach (KeyValuePair<string, SessionInfo> pair in sessions) {
            if (pair.Value.ExpiresUtc < DateTime.UtcNow) {
                expired.Add(pair.Key);
            }
        }
        for (int i = 0; i < expired.Count; i++) {
            sessions.Remove(expired[i]);
        }
    }

    private static string IssueToken(int userId) {
        byte[] bytes = new byte[32];
        RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider();
        rng.GetBytes(bytes);
        rng.Dispose();
        string token = Convert.ToBase64String(bytes);
        SessionInfo info = new SessionInfo();
        info.UserId = userId;
        info.ExpiresUtc = DateTime.UtcNow.AddHours(SessionHours);
        lock (sessionLock) {
            PruneExpired_NoLock();
            sessions[token] = info;
        }
        return token;
    }

    private int RequireAuthenticatedUserId() {
        if (Authentication == null || Authentication.Token == null || Authentication.Token.Length == 0) {
            throw Unauthorized();
        }
        lock (sessionLock) {
            PruneExpired_NoLock();
            SessionInfo session;
            if (!sessions.TryGetValue(Authentication.Token, out session) || session.ExpiresUtc < DateTime.UtcNow) {
                throw Unauthorized();
            }
            if (Authentication.UserId != 0 && Authentication.UserId != session.UserId) {
                throw Unauthorized();
            }
            return session.UserId;
        }
    }

    private int BindUserId(int requestedId) {
        int authId = RequireAuthenticatedUserId();
        if (requestedId != authId) {
            throw Forbidden();
        }
        return authId;
    }

    [WebMethod]
    public string Authenticate(int userId) {
        if (userId <= 0) {
            throw Unauthorized();
        }
        DataSetTableAdapters.denemeTableAdapter adp = new denemeTableAdapter();
        DataTable dt = adp.GetDataByid(userId);
        if (dt == null || dt.Rows.Count == 0) {
            throw Unauthorized();
        }
        return IssueToken(userId);
    }

    [WebMethod]
    [SoapHeader("Authentication")]
    public void setNotificationState(int state,int id) {
        int userId = BindUserId(id);
        DataSetTableAdapters.denemeTableAdapter adp = new denemeTableAdapter();
        adp.UpdateQuery(state, userId);
    }
    [WebMethod]
    [SoapHeader("Authentication")]
    public int getNotificationState(int id) {
        int userId = BindUserId(id);
        DataSetTableAdapters.denemeTableAdapter adp = new denemeTableAdapter();
        DataTable dt = adp.GetDataByid(userId);
        int state = Convert.ToInt32(dt.Rows[0]["bildirim"].ToString());
        return state;
        
    }
    [WebMethod]
    public string insertnewuser(int id) {
        if (id <= 0) {
            throw Unauthorized();
        }
        DataSetTableAdapters.denemeTableAdapter adp = new denemeTableAdapter();
        adp.InsertQuery(id, 0);
        NotificationLocationTableAdapter nadp = new NotificationLocationTableAdapter();
        nadp.InsertQuery(id, 0);
        return IssueToken(id);
    }

    [WebMethod]
    [SoapHeader("Authentication")]
    public void insertNewItem(String barcode,String Name) {
        RequireAuthenticatedUserId();
        DataSetTableAdapters.UrunlerTableAdapter dap = new UrunlerTableAdapter();
        dap.InsertUrunler(barcode, Name);

    }

    [WebMethod]
    [SoapHeader("Authentication")]
    public string getItemNameByBarcode(String barcode) {
        RequireAuthenticatedUserId();
        DataSetTableAdapters.UrunlerTableAdapter adp = new UrunlerTableAdapter();
        DataTable dt =adp.GetDataByBarcode(barcode);
        string name = dt.Rows[0]["Name"].ToString();
        return name;
    
    }
    [WebMethod]
    [SoapHeader("Authentication")]
    public String[] getMarketNameByItemName(String name) {
        RequireAuthenticatedUserId();
        DataSetTableAdapters.depoTableAdapter adp = new depoTableAdapter();
        DataTable dt = adp.GetDataByUrunName(name);
        String[] marketler = new String[dt.Rows.Count];
        for (int i = 0; i < dt.Rows.Count; i++)
        {
            marketler[i] = dt.Rows[i]["MarketName"].ToString();
        }
       
        return marketler;
    }
    [WebMethod]
    [SoapHeader("Authentication")]
    public String[] getItemPriceByItemName(string name) {
        RequireAuthenticatedUserId();
        DataSetTableAdapters.depoTableAdapter adp = new depoTableAdapter();
        DataTable dt = adp.GetDataByUrunName(name);
        String[] marketler = new String[dt.Rows.Count];
        for (int i = 0; i < dt.Rows.Count; i++)
        {
            marketler[i] = dt.Rows[i]["Fiyat"].ToString();
        }

        return marketler;

    }
    [WebMethod]
    [SoapHeader("Authentication")]
    public string getItemMarketNameByPriceAndItemName(string name, string price) {
        RequireAuthenticatedUserId();
        Double para = Convert.ToDouble(price);
        DataSetTableAdapters.depoTableAdapter adp = new depoTableAdapter();
        DataTable dt = adp.GetDataByNameAndPrice(name, para);
        return dt.Rows[0]["MarketName"].ToString();

    }

    [WebMethod]
    [SoapHeader("Authentication")]
    public int getRainRate() {
        RequireAuthenticatedUserId();
        DataSetTableAdapters.RainTableAdapter dt = new DataSetTableAdapters.RainTableAdapter();
        DataTable dataTable = dt.GetData();
        string deneme = dataTable.Rows[0]["rainRate"].ToString();
        int donus = Int32.Parse(deneme);
        return donus;

    }
    [WebMethod]
    [SoapHeader("Authentication")]
    public void setRainRate(int _rainRate) {
        RequireAuthenticatedUserId();
        DataSetTableAdapters.RainTableAdapter dt = new RainTableAdapter();
        dt.UpdateQuery(_rainRate);

    }
    [WebMethod]
    [SoapHeader("Authentication")]
    public void insertNewLocation(int userId,string longitute,string latitute) {
        int authId = BindUserId(userId);
        LocationResultsTableAdapter adp = new LocationResultsTableAdapter();
        DataTable dt = adp.GetDataByUserId(authId);
        if (dt.Rows.Count>0)
        {
            adp.UpdateQueryByUserId(longitute, latitute, authId);
            
        }
        else
        {
            adp.InsertQuery(authId, longitute, latitute);
        }

    }

    [WebMethod]
    [SoapHeader("Authentication")]
    public int findCloseHelper(int userId) {
        int authId = BindUserId(userId);
        LocationResultsTableAdapter adp = new LocationResultsTableAdapter();
        DataTable dt = adp.GetDataByUserId(authId);
        if (dt.Rows.Count > 0)
        {
            double _userLongitute = Convert.ToDouble(dt.Rows[0]["longitute"]);
            double _userLatitute = Convert.ToDouble(dt.Rows[0]["latitute"]);
            ArrayList listOfDistance = new ArrayList();
            ArrayList listOfUsers = new ArrayList();
            DataTable dtAllVariables = adp.GetData();
            // int index=dtAllVariables.Rows.IndexOf(dt.Rows[0]);
            // dtAllVariables.Rows[index].Delete();
            float distance;
            foreach (DataRow dr in dtAllVariables.Rows)
            {

                distance = computeDistanceAndBearing(_userLatitute, _userLongitute, Convert.ToDouble(dr["latitute"]), Convert.ToDouble(dr["longitute"]));
                listOfDistance.Add(distance);
                listOfUsers.Add(Convert.ToInt32(dr["UserId"]));

            }
            ArrayList _newDistances = new ArrayList(listOfDistance);
            _newDistances.Sort();
            int index = listOfDistance.IndexOf(_newDistances[1]);
            //listOfDistance.Sort();
            return Convert.ToInt32(listOfUsers[index]);
        }
        else return 0;
    }
    private float computeDistanceAndBearing(double lat1, double lon1,
       double lat2, double lon2)
    {

        int MAXITERS = 20;
        lat1 *= Math.PI / 180.0;
        lat2 *= Math.PI / 180.0;
        lon1 *= Math.PI / 180.0;
        lon2 *= Math.PI / 180.0;

        double a = 6378137.0; 
        double b = 6356752.3142; 
        double f = (a - b) / a;
        double aSqMinusBSqOverBSq = (a * a - b * b) / (b * b);
        
        double L = lon2 - lon1;
        double A = 0.0;
        double U1 = Math.Atan((1.0 - f) * Math.Tan(lat1));
        double U2 = Math.Atan((1.0 - f) * Math.Tan(lat2));

        double cosU1 = Math.Cos(U1);
        double cosU2 = Math.Cos(U2);
        double sinU1 = Math.Sin(U1);
        double sinU2 = Math.Sin(U2);
        double cosU1cosU2 = cosU1 * cosU2;
        double sinU1sinU2 = sinU1 * sinU2;

        double sigma = 0.0;
        double deltaSigma = 0.0;
        double cosSqAlpha = 0.0;
        double cos2SM = 0.0;
        double cosSigma = 0.0;
        double sinSigma = 0.0;
        double cosLambda = 0.0;
        double sinLambda = 0.0;
       
        double lambda = L; // initial guess
        for (int iter = 0; iter < MAXITERS; iter++)
        {
            double lambdaOrig = lambda;
            cosLambda = Math.Cos(lambda);
            sinLambda = Math.Sin(lambda);
            double t1 = cosU2 * sinLambda;
            double t2 = cosU1 * sinU2 - sinU1 * cosU2 * cosLambda;
            double sinSqSigma = t1 * t1 + t2 * t2; // (14)
            sinSigma = Math.Sqrt(sinSqSigma);
            cosSigma = sinU1sinU2 + cosU1cosU2 * cosLambda; // (15)
            sigma = Math.Atan2(sinSigma, cosSigma); // (16)
            double sinAlpha = (sinSigma == 0) ? 0.0 :
                cosU1cosU2 * sinLambda / sinSigma; // (17)
            cosSqAlpha = 1.0 - sinAlpha * sinAlpha;
            cos2SM = (cosSqAlpha == 0) ? 0.0 :
                cosSigma - 2.0 * sinU1sinU2 / cosSqAlpha; // (18)

            double uSquared = cosSqAlpha * aSqMinusBSqOverBSq; // defn
            A = 1 + (uSquared / 16384.0) * // (3)
                (4096.0 + uSquared *
                 (-768 + uSquared * (320.0 - 175.0 * uSquared)));
            double B = (uSquared / 1024.0) * // (4)
                (256.0 + uSquared *
                 (-128.0 + uSquared * (74.0 - 47.0 * uSquared)));
            double C = (f / 16.0) *
                cosSqAlpha *
                (4.0 + f * (4.0 - 3.0 * cosSqAlpha)); // (10)
            double cos2SMSq = cos2SM * cos2SM;
            deltaSigma = B * sinSigma * // (6)
                (cos2SM + (B / 4.0) *
                 (cosSigma * (-1.0 + 2.0 * cos2SMSq) -
                  (B / 6.0) * cos2SM *
                  (-3.0 + 4.0 * sinSigma * sinSigma) *
                  (-3.0 + 4.0 * cos2SMSq)));

            lambda = L +
                (1.0 - C) * f * sinAlpha *
                (sigma + C * sinSigma *
                 (cos2SM + C * cosSigma *
                  (-1.0 + 2.0 * cos2SM * cos2SM))); // (11)

            double delta = (lambda - lambdaOrig) / lambda;
            if (Math.Abs(delta) < 1.0e-12)
            {
                break;
            }
        }

        float distance = (float)(b * A * (sigma - deltaSigma));
        return distance;
    }
    [WebMethod]
    [SoapHeader("Authentication")]
    public int getNotificationLocationState(int userId) {
        int authId = BindUserId(userId);
        NotificationLocationTableAdapter adp = new NotificationLocationTableAdapter();
        DataTable dt = adp.GetDataByUserId(authId);
        return Convert.ToInt32(dt.Rows[0]["state"]);

    }
    [WebMethod]
    [SoapHeader("Authentication")]
    public void setNotificationLocationState(int userId, int state) {
        int authId = BindUserId(userId);
        NotificationLocationTableAdapter adp = new NotificationLocationTableAdapter();
        adp.UpdateQueryByUserId(state, authId);

    }

    [WebMethod]
    [SoapHeader("Authentication")]
    public ArrayList getAllBooks() {
        RequireAuthenticatedUserId();
        libraryTableAdapter adp = new libraryTableAdapter();
            DataTable dt = adp.GetData();
            ArrayList list = new ArrayList();
           for (int i = 0; i < dt.Rows.Count; i++)
            {
                list.Add(dt.Rows[i]["BookName"].ToString());
                list.Add(dt.Rows[i]["Url"].ToString());
            }
           return list;
    }

    [WebMethod]
    [SoapHeader("Authentication")]
    public string getBooksUrl(string bookName) {
        RequireAuthenticatedUserId();
        libraryTableAdapter adp = new libraryTableAdapter();
        DataTable dt = adp.GetDataByBookName(bookName);
        return dt.Rows[0]["Url"].ToString();
    }

    [WebMethod]
    [SoapHeader("Authentication")]
    public void insertNewBook(string bookName, string url, string writerName) {
        RequireAuthenticatedUserId();
        DataSetTableAdapters.libraryTableAdapter adp = new libraryTableAdapter();
        adp.InsertQuery(bookName, url, writerName);

    }

    [WebMethod]
    [SoapHeader("Authentication")]
    public ArrayList getGazeteOrMakale() {
        RequireAuthenticatedUserId();
        gazetelerTableAdapter adp = new gazetelerTableAdapter();
        DataTable dt = adp.GetData();
        ArrayList list = new ArrayList();
        for (int i = 0; i < dt.Rows.Count; i++)
        {
            list.Add(dt.Rows[i]["GazeteYazarAd"].ToString());
            list.Add(dt.Rows[i]["Url"].ToString());
        }
        return list;
    }
    [WebMethod]
    [SoapHeader("Authentication")]
    public string getGazeteOrMakaleByEntryName(string entryName) {
        RequireAuthenticatedUserId();
        gazetelerTableAdapter adp = new gazetelerTableAdapter();
        DataTable dt = adp.GetDataByGazeteMakaleAd(entryName);
        return dt.Rows[0]["Url"].ToString();

    }
    public void insertNewGazeteOrMakale(string entryName, string Url) {

        gazetelerTableAdapter adp = new gazetelerTableAdapter();
        adp.InsertQuery(entryName, Url);

    }




}
