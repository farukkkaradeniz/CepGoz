package com.cepgoz.kou.cepgoz;

import org.junit.Test;

import static org.junit.Assert.*;

public class SoapAuthTest {
    @Test
    public void canAccessUser_allowsOnlyAuthenticatedOwner() throws Exception {
        assertTrue(SoapAuth.canAccessUser(7803414, 7803414));
        assertFalse(SoapAuth.canAccessUser(7803414, 1));
        assertFalse(SoapAuth.canAccessUser(0, 0));
        assertFalse(SoapAuth.canAccessUser(-1, -1));
    }

    @Test
    public void setSession_storesAuthenticatedUser() throws Exception {
        SoapAuth.setSession(42, "session-token");
        assertEquals(42, SoapAuth.getUserId());
        assertEquals("session-token", SoapAuth.getToken());
        assertTrue(SoapAuth.canAccessUser(SoapAuth.getUserId(), 42));
        assertFalse(SoapAuth.canAccessUser(SoapAuth.getUserId(), 7));
    }
}
