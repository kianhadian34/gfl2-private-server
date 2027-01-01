using System;
using ElmoSimulator.Common.Networking;
using ElmoSimulator.Common.Proto;

namespace ElmoSimulator.GameServer.Handlers
{
    public sealed class RedDotHandler : RedDotHandlerBase
    {
        // P600: SC_RedDotInfo (29901) used to be a 0-byte reply. Retail's is a 68 B map of
        // red-dot buckets (key -> id list, e.g. 2:[...], 3:[...], 4:[...]); the client asks
        // for it at every Crew Deck entry. Bytes below are retail's own reply from the
        // crewdeck capture.
        private const string RedDotBase64 = "CkIKCggCEgYKBIOS9AEKKggDEiYKJNsE3ATdBNkExoUGx4UGyIUG2gS/hQbJAbqFBruFBr2FBr6FBgoICAQSBAoCqRQ=";

        public override void HandleRedDotInfo(CS_RedDotInfo request, Connection connection)
        {
            SC_RedDotInfo response = SC_RedDotInfo.Parser.ParseFrom(Convert.FromBase64String(RedDotBase64));
            connection.Send(response);
        }
    }
}
