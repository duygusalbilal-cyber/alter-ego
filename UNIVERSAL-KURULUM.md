# ALTER EGO Universal
GitHub Pages root (main / root) serves index.html. Windows source is unchanged.

## Cloud setup (one-time)
1. Create a Supabase project. In SQL Editor run `supabase/schema.sql`.
2. In Authentication create your own email/password user, verify email, copy its UUID. Disable public signups if this is a private app.
3. In Edge Functions create/deploy a function named `chat` using `supabase/functions/chat/index.ts` (or use Supabase CLI: `supabase link --project-ref YOUR_REF`, `supabase functions deploy chat`). Keep JWT verification enabled where compatible; the function also validates the token itself.
4. In Edge Function secrets set `GROQ_API_KEY` to your own Groq key and `AE_ALLOWED_USER_ID` to your user UUID. Never commit these secrets. The function allows AI only for that UUID. Configure provider spending limits where available.
5. In web Ayarlar enter project URL and public anon/publishable key (never service role), save, log in. Use Buluta gönder / Buluttan al to copy snapshots between devices. This replaces the destination snapshot after confirmation; no automatic merge. Sign in again after reload. Local data is not encrypted and stays in browser storage; do not use shared devices. Browser storage quota limits images and backups.
6. Windows EXE data is separate; import an exported Windows character JSON via Discover. Native Windows chat/history sync is not implemented.
7. iPhone: Safari > Share > Add to Home Screen. Android: Chrome menu > Install/Add to Home Screen. Offline shell and local data work after first successful online load; AI/cloud need internet.

Validation: JavaScript syntax checked; real browser, Supabase deployment, and device tests still required. No public community or AI image generation.
