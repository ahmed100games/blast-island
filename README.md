# Blast Island

A browser game, played at https://ahmed100games.github.io/blast-island/

## The Ably token, plainly

Rooms run on Ably. The page fetches `docs/ably-token.json` at start; a GitHub
Actions workflow (`.github/workflows/ably-token.yml`) mints it hourly from the
`ABLY_KEY` repository secret and commits it.

What that token is: a shared bearer token for the game's room channels
(`blast:room:*`), valid for about two hours. Anyone who reads the page can read
that token and connect to any room for as long as it lives, and a room code is
four characters, so it is not a secret.

What it is not: it is not private and it is not a production system. Do not put
anything personal or worth protecting in a room. The API key itself never leaves
the repository secret, but the token minted from it is public by design.

If this ever needs to be real, the fix is a small server that mints a token per
connection instead of publishing one to the site. There is no such server today.
