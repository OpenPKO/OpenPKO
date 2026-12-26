# Release OpenPKO

Start a release of the client and the conversion tool with the
[Release workflow](https://github.com/OpenPKO/OpenPKO/actions/workflows/release.yml).

## Choose the version

The version is MAJOR.MINOR.PATCH:

- **MAJOR** is 0 for now.
- **MINOR** is for new features and for changes that need newly converted content.
- **PATCH** is for bug fixes.

## Release

1. Open the Release workflow and select **Run workflow**.
2. Select `develop`, type the version and leave **Build only** empty.

The workflow then:

1. Moves the entries from `changelog/` into `CHANGELOG.md` and commits that to `develop`.
2. Builds all files from that commit.
3. Creates the tag on that commit and the GitHub release with the changelog text of the version.
4. Posts the changelog text to Discord.

You can merge pull requests during the run. They are not part of the release.

The workflow stops before it changes anything in these cases:

- The branch is not `develop`.
- The version is not MAJOR.MINOR.PATCH.
- The tag already exists.
- There are no new entries, and `CHANGELOG.md` doesn't have the version.

## If the run fails

If a build fails, the workflow creates no tag and no release. The changelog commit stays on `develop`. Fix the problem
on `develop` and start a new run with the same version. The new run builds the newest commit of `develop`, adds any new
entries to the version and sets the new date.

Don't use **Re-run failed jobs** on an old run. It builds the old commit, without the entries that came later.

Start a new run with the same version in these cases too:

- The push to `develop` fails because someone merged a pull request at the same moment.
- GitHub refuses the tag. This can happen when a pull request changes a workflow file on `develop` during the release.
