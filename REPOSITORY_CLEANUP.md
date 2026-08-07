# Repository cleanup notes

This package was prepared for GitHub by removing generated or local-only files from the supplied project archive.

Excluded categories include:

- Visual Studio `.vs` caches
- `bin` and `obj` build outputs
- `node_modules` dependencies
- build logs and local backup files
- embedded ZIP/7z/RAR archives
- common OS metadata

These files can be regenerated locally and should not normally be committed.
