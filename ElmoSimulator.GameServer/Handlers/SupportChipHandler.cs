using System;
using ElmoSimulator.Common.Networking;
using ElmoSimulator.Common.Proto;

namespace ElmoSimulator.GameServer.Handlers
{
    public sealed class SupportChipHandler : SupportChipHandlerBase
    {
        // P600: CS_SupportChip (22061) is asked by the client on every login and again at
        // every Crew Deck entry, and the handler used to be an empty method -- SC_SupportChip
        // (22062) never went out, leaving the client's support-chip list null for the whole
        // session (the only unanswered request in a session besides GuildApplyList and
        // NrtPvpInfo). The bytes below are retail's own SC_SupportChip payload from the
        // steam6 login capture (881 B, the fullest of its ten replies): a flat list of owned
        // chips MCFANDPJCGB { Id, StcId, MDFIDAFPBJN, ACEIFDEGLMH stat vector }.
        private const string ChipsBase64 =
            "ChAIgwEQuKCAASIGAAAAADwAChAIWBCjr4ABIgcAAADIAQAAChAIbRCmr4ABIgcAAAAAAMgBChAIgQEQpaiAASIGAAAUaQAA"
            + "ChAIiQEQ1Z+AASIGACgAAAAAChEIpQEQjbCAASIHMgAAiQIAAAoPCDoQ1p+AASIGAAAAAAAoCg8IUhC9oIABIgYAAAA3CgAK"
            + "DwhEEJ2ogAEiBngAAAAAAAoPCEoQoKGAASIGAA9BAAAAChAIXBDuqYABIgcAAAAZkQEAChAIngEQvqeAASIGAAAAAABLChAI"
            + "pwEQu6CAASIGNwAKAAAAChAINxClr4ABIgcAyAEAAAAACg8IPBC7p4ABIgYAAABLAAAKDwgfELungAEiBgAAAEsAAAoPCCcQ"
            + "n6GAASIGQQAAAAAPCg8IURC2oIABIgYAADwAAAAKDwhTELaggAEiBgAAPAAAAAoQCHoQ+rCAASIHQQAtAADKAgoQCLkBENGf"
            + "gAEiBigAAAAAAAoPCA0Q0p+AASIGAAAoAAAACg8IDxC2oIABIgYAADwAAAAKDwhOEJ+ogAEiBgAAAHgAAAoQCFYQoa+AASIH"
            + "yAEAAAAAAAoPCHUQ0Z+AASIGKAAAAAAACg8IexCaoYABIgYAAEsAAAAKEAimARCfqIABIgYAAAB4AAAKDwgsELiggAEiBgAA"
            + "AAA8AAoQCEsQ+rCAASIHLQAAAEHKAgoQCKMBEJqhgAEiBgAASwAAAAoPCAsQ0p+AASIGAAAoAAAAChAIRxDzsIABIgcA4wIA"
            + "AABBCg8IfRC5oIABIgYAPAAAAAAKEAiCARC1oIABIgY8AAAAAAAKEAiYARC7p4ABIgYAAABLAAAKEQisARCQsIABIgcyAAAA"
            + "AIkCChAIQRCGqYABIgcAAAAAAJYBCg8ISRCboYABIgYAAABLAAAKEAi1ARC+p4ABIgYAAAAAAEsKDwgIENOfgAEiBgAAACgA"
            + "AAoQCDgQpq+AASIHAAAAAADIAQoQCGkQpK+AASIHAAAAAMgBAAoQCIsBENSfgAEiBgAAAAAoAAoPCAUQ1p+AASIGAAAAAAAo"
            + "Cg8IEBCRqYABIgYAfQ8ZAAAKEAhwEKKvgAEiBwAAyAEAAAAKEAiFARC7oIABIgY3AAAAAAoKEAipARC7oIABIgY3AAAAAAoK"
            + "EAitARDVn4ABIgYAKAAAAAA=";

        public override void HandleSupportChip(CS_SupportChip request, Connection connection)
        {
            SC_SupportChip response = SC_SupportChip.Parser.ParseFrom(Convert.FromBase64String(ChipsBase64));
            connection.Send(response);
        }
    }
}
