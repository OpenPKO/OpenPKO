# Changelog entries

Add an entry if people who use the client or the conversion tool will notice your change. Put it in the same pull
request. Code cleanup, tests, developer docs and fixes for unreleased bugs don't need an entry.

Create a `.md` file here with any name:

```markdown
### Features

- Added a colour picker for ships.

### Bugfixes

- [Conversion tool] Fixed a crash during map conversion. (#123)
```

The allowed headings are `Features`, `Changes`, `Optimizations` and `Bugfixes`. Use only the ones you need.

Game changes don't need a label. If you changed another tool, start the entry with its label from
[labels.txt](labels.txt). If the tool has no label, add one to that file.

Describe what people will notice. Write "Fixed a crash when you open the chat", not "Fixed a null reference in
`ChatPresenter`".

If your change affects something that already has an entry here, update that entry.

Don't edit `CHANGELOG.md`. The [release workflow](../docs/releasing.md) moves the entries there.
