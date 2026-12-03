# Golden Heart policy branding

Published on 21 November 2026. Privacy, Terms, and Support display **Golden Heart** and **Золотое сердце**. The three HTML files contain 15 name substitutions from the 1 November edition. Their policy clauses, effective dates, contacts, and links match that edition.

The static-page updater verified the staged files and the pinned 1 November VPS hashes before replacing the three pages. Its rollback backup was saved on the VPS. Caddy served requests throughout the update. An independent HTTPS check returned HTTP 200 for all three pages, matched the [publication manifest](public/pages.sha256.json), and confirmed the new branding. [Public verification receipt](VerifiedPublic.json)

Use [the guarded updater](../Production130/public/Update-PublicPages130.ps1) with this package's `public` directory and `-ExpectedCurrentRevision '2026-11-01'`. The `-Check` switch runs the read-only preflight.

[Privacy Policy](https://api.novamind-it.ru/privacy) · [Terms of Use](https://api.novamind-it.ru/terms) · [Support](https://api.novamind-it.ru/support)
