# Contribute to OpenPKO

Looking to contribute something to OpenPKO? **Here's how you can help.**

Please take a moment to review this document in order to make the contribution process easy and effective for everyone
involved.

## What we accept

Before you start working on a new feature, a big change, adding a dependency or changing the converted file formats,
please check with the maintainers first. You
can do this by opening an issue or asking on [Discord](https://openpko.org/discord).

These can be contributed without prior confirmation:

- Bug fixes
- Tests
- Documentation
- Translations

## Using the issue tracker

* Please **do not** use the issue tracker for help playing or using OpenPKO.
  Please try [Discord](https://openpko.org/discord) instead.
* Please **do not** derail or troll issues. Keep the discussion on topic and respect the opinions of others.

## Bug reports

The [issue tracker](https://github.com/OpenPKO/OpenPKO/issues) is the preferred channel for [bug reports](#bug-reports).

A bug is a **demonstrable problem** that is caused by the code in the repository.
Good bug reports are extremely helpful, so thanks!

Guidelines for bug reports:

1. Check if the bug has already been reported or fixed.
2. Report one bug per issue. If you have multiple bugs, please create multiple issues.
3. Provide reproducible steps if possible.

A good bug report should include enough information for developers to reproduce the problem. Please include:

- The OpenPKO version
- Your operating system
- What happened, and what you expected to happen
- Logs if applicable

## Pull requests

Good pull requests including patches, improvements, and new features, are very helpful.

Every pull request should have a clear scope without unrelated changes.

1. Fork the repository and clone it to your local machine.
2. [Build OpenPKO from sources](docs/building.md).
3. Branch off `develop`.
4. Make your changes.
5. If change is not internal add a [changelog entry](changelog/README.md).
6. Push your changes to your fork
   and [open a pull request](https://docs.github.com/en/pull-requests/collaborating-with-pull-requests/creating-a-pull-request-from-a-fork)
   against `develop`.

### Pull request validation

Continuous integration (CI) tools monitor pull requests, and help us identify build and code quality issues.

The results of the CI tests will show on your pull request.

## Legal stuff

OpenPKO source code is licensed under the [GNU General Public License v3.0](LICENSE). By submitting a pull request, you
agree to license your contribution under the same terms.

This contributing guide is adapted
from [OpenTTD's guide](https://github.com/OpenTTD/OpenTTD/blob/master/CONTRIBUTING.md).
