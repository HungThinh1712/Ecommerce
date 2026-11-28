"use client";

import { useEffect, useState } from "react";
import { api, clearSession, Problem, readSession, saveSession, type CurrentUser, type TokenPair } from "@atelier/ui";

export default function AccountPage() {
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<unknown>(null);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    if (!readSession()) return;
    api<CurrentUser>("/api/v1/auth/me").then(setUser).catch(() => setUser(null));
  }, []);

  if (user) {
    return (
      <section className="a-panel">
        <p className="a-kicker">Account</p>
        <h1 className="a-title">{user.displayName}</h1>
        <p className="a-lead">{user.email}</p>
        <p>{user.roles.join(", ")}</p>
        <button
          className="a-button-quiet"
          type="button"
          onClick={async () => {
            const session = readSession();
            if (session) {
              await api("/api/v1/auth/logout", {
                method: "POST",
                body: JSON.stringify({ refreshToken: session.refreshToken, allDevices: false }),
              }).catch(() => undefined);
            }
            clearSession();
            setUser(null);
          }}
        >
          Sign out
        </button>
      </section>
    );
  }

  return (
    <section>
      <p className="a-kicker">Account</p>
      <h1 className="a-title">Come in.</h1>
      <form
        className="a-form"
        onSubmit={async (event) => {
          event.preventDefault();
          setPending(true);
          setError(null);
          try {
            const tokens = await api<TokenPair>("/api/v1/auth/login", {
              method: "POST",
              body: JSON.stringify({ email, password }),
            });
            saveSession({
              accessToken: tokens.accessToken,
              refreshToken: tokens.refreshToken,
              displayName: email,
              email,
              roles: [],
            });
            const me = await api<CurrentUser>("/api/v1/auth/me");
            saveSession({
              accessToken: tokens.accessToken,
              refreshToken: tokens.refreshToken,
              displayName: me.displayName,
              email: me.email,
              roles: me.roles,
            });
            setUser(me);
          } catch (reason) {
            setError(reason);
          } finally {
            setPending(false);
          }
        }}
      >
        <label>
          Email
          <input type="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
        </label>
        <label>
          Password
          <input type="password" value={password} onChange={(event) => setPassword(event.target.value)} required />
        </label>
        {error ? <Problem error={error} /> : null}
        <button className="a-button" type="submit" disabled={pending}>Sign in</button>
        <a href="/account/register">Create an account</a>
      </form>
    </section>
  );
}
