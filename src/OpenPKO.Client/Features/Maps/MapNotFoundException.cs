using System.Collections.Generic;

namespace OpenPKO.Client.Features.Maps;

public class MapNotFoundException(string message) : KeyNotFoundException(message)
{
}
