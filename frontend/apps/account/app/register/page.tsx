"use client";

import { useState } from "react";
import { api, Problem, saveSession, type CurrentUser, type TokenPair } from "@atelier/ui";

export default function RegisterPage() {
  const [displayName, setDisplayName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<unknown>(null);
  const [done, setDone] = useState(false);
  const [pending, setPending] = useState(false);

  return (
    <section>
      <p className="a-kicker">Account</p>
      <h1 className="a-title">Join the house.</h1>
      <p className="a-lead">Use 8 or more characters, with an uppercase letter, a lowercase letter, and a digit.</p>
      <form
        className="a-form"
        onSubmit={async (event) => {
          event.preventDefault();
          setPending(true);
          setError(null);
          try {
            const tokens = await api<TokenPair>("/api/v1/auth/register", {
              method: "POST",
              body: JSON.stringify({ email, password, displayName }),
            });
            saveSession({
              accessToken: tokens.accessToken,
              refreshToken: tokens.refreshToken,
              displayName,
              email,
              roles: ["Customer"],
            });
            const me = await api<CurrentUser>("/api/v1/auth/me");
            saveSession({
              accessToken: tokens.accessToken,
              refreshToken: tokens.refreshToken,
              displayName: me.displayName,
              email: me.email,
              roles: me.roles,
            });
            setDone(true);
          } catch (reason) {
            setError(reason);
          } finally {
            setPending(false);
          }
        }}
      >
        <label>
          Name
          <input value={displayName} onChange={(event) => setDisplayName(event.target.value)} required />
        </label>
        <label>
          Email
          <input type="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
        </label>
        <label>
          Password
          <input type="password" value={password} onChange={(event) => setPassword(event.target.value)} required />
        </label>
        {error ? <Problem error={error} /> : null}
        {done ? <p>The account is open. <a href="/shop">Browse the collection</a></p> : null}
        <button className="a-button" type="submit" disabled={pending}>Create account</button>
      </form>
    </section>
  );
}
