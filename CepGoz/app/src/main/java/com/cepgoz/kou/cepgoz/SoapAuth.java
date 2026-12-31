package com.cepgoz.kou.cepgoz;

import android.os.StrictMode;

import com.cepgoz.kou.cepgoz.arama.DataHolder;
import com.cepgoz.kou.cepgoz.arama.Id;
import com.quickblox.users.model.QBUser;

import org.ksoap2.SoapEnvelope;
import org.ksoap2.serialization.SoapObject;
import org.ksoap2.serialization.SoapSerializationEnvelope;
import org.ksoap2.transport.HttpTransportSE;
import org.kxml2.kdom.Element;
import org.kxml2.kdom.Node;

public final class SoapAuth {

    private static final String NAMESPACE = "http://tempuri.org/";
    private static final String URL = "http://farukkaradeniz.com/WebService1.asmx";
    private static int userId;
    private static String token;

    private SoapAuth() {
    }

    public static synchronized void setSession(int id, String sessionToken) {
        userId = id;
        token = sessionToken;
    }

    public static synchronized int getUserId() {
        return userId;
    }

    public static synchronized String getToken() {
        return token;
    }

    public static boolean canAccessUser(int authenticatedUserId, int requestedUserId) {
        return authenticatedUserId > 0 && authenticatedUserId == requestedUserId;
    }

    public static synchronized boolean authenticate(int id) {
        if (id <= 0) {
            return false;
        }
        StrictMode.ThreadPolicy policy = new StrictMode.ThreadPolicy.Builder().permitAll().build();
        StrictMode.setThreadPolicy(policy);
        String METHOD_NAME = "Authenticate";
        String SOAP_ACTION = "http://tempuri.org/Authenticate";
        try {
            SoapObject request = new SoapObject(NAMESPACE, METHOD_NAME);
            request.addProperty("userId", id);
            SoapSerializationEnvelope envelope = new SoapSerializationEnvelope(SoapEnvelope.VER11);
            envelope.dotNet = true;
            envelope.setOutputSoapObject(request);
            HttpTransportSE androidHttpTransport = new HttpTransportSE(URL);
            androidHttpTransport.call(SOAP_ACTION, envelope);
            Object result = envelope.getResponse();
            if (result == null) {
                return false;
            }
            String sessionToken = result.toString();
            if (sessionToken.length() == 0) {
                return false;
            }
            userId = id;
            token = sessionToken;
            return true;
        } catch (Exception e) {
            return false;
        }
    }

    public static void attach(SoapSerializationEnvelope envelope) {
        ensureAuthenticated();
        Element header = new Element().createElement(NAMESPACE, "AuthHeader");
        Element userIdElement = header.createElement(NAMESPACE, "UserId");
        userIdElement.addChild(Node.TEXT, Integer.toString(getUserId()));
        header.addChild(Node.ELEMENT, userIdElement);
        Element tokenElement = header.createElement(NAMESPACE, "Token");
        String sessionToken = getToken();
        tokenElement.addChild(Node.TEXT, sessionToken == null ? "" : sessionToken);
        header.addChild(Node.ELEMENT, tokenElement);
        envelope.headerOut = new Element[] { header };
    }

    private static synchronized void ensureAuthenticated() {
        if (token != null && token.length() > 0) {
            return;
        }
        int id = Id.id;
        QBUser logged = DataHolder.getLoggedUser();
        if (logged != null && logged.getId() != null) {
            id = logged.getId();
        }
        authenticate(id);
    }
}
