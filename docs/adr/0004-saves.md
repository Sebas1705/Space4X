# 4. A save is a snapshot written by the same code that computes the checksum

Accepted, 2026-12-24.

**Decision.** Each object describes its fields once in `Sync`, which writes, reads and hashes. The file carries a format version, the hash of the content and a checksum, and it is written to a temporary file first.

**Consequences.** A field that is forgotten is missing from both save and checksum, so the save-and-continue tests catch it. Saves from another version or content are refused; migrations are needed before the first public release.
