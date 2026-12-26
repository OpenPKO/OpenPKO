using System;

namespace OpenPKO.Client.Cli.Core;

public class StepFailedException(string reason) : Exception(reason);
