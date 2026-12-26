using System;
using System.Collections.Generic;
using CaseUnknown.Network.Core;
using CaseUnknown.Network.Lobby;
using CaseUnknown.Roles;

internal static class Program
{
    private static int _passed;
    private static int _failed;

    private static void Assert(bool condition, string name)
    {
        if (condition)
        {
            _passed++;
            Console.WriteLine($"[PASS] {name}");
        }
        else
        {
            _failed++;
            Console.WriteLine($"[FAIL] {name}");
        }
    }

    private static void AssertThrows<T>(Action action, string name) where T : Exception
    {
        try
        {
            action();
            _failed++;
            Console.WriteLine($"[FAIL] {name} (expected {typeof(T).Name})");
        }
        catch (T)
        {
            _passed++;
            Console.WriteLine($"[PASS] {name}");
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine($"[FAIL] {name} (got {ex.GetType().Name})");
        }
    }

    private static int Main()
    {
        // 1. NetworkConfig
        Assert(NetworkConfig.ResolveAppId(SteamBuildEnvironment.DevelopmentSpaceWar480, 0) == 480u, "Dev resolves App ID 480");
        AssertThrows<InvalidOperationException>(() => NetworkConfig.ResolveAppId(SteamBuildEnvironment.Production, 0), "Prod rejects App ID 0");
        AssertThrows<InvalidOperationException>(() => NetworkConfig.ResolveAppId(SteamBuildEnvironment.Production, 480), "Prod rejects App ID 480");
        Assert(NetworkConfig.ResolveAppId(SteamBuildEnvironment.Production, 1234567) == 1234567u, "Prod accepts valid App ID");

        // 2. LobbyRules.CanJoin
        Assert(LobbyRules.CanJoin(0, 6), "CanJoin allows 0/6");
        Assert(LobbyRules.CanJoin(5, 6), "CanJoin allows 5/6");
        Assert(!LobbyRules.CanJoin(6, 6), "CanJoin blocks 6/6");
        Assert(!LobbyRules.CanJoin(6, 10), "CanJoin enforces hard cap 6 even if maxPlayers > 6");

        // 3. LobbyRules.CanStartGame
        var twoReady = new List<LobbyMemberState>
        {
            new LobbyMemberState(0, 100, "Host", true, true),
            new LobbyMemberState(1, 101, "P2", false, true)
        };
        Assert(LobbyRules.CanStartGame(twoReady, true, true, out _), "Early dev allows 2 ready players");
        Assert(!LobbyRules.CanStartGame(twoReady, true, false, out _), "Standard mode blocks <4 players");
        Assert(!LobbyRules.CanStartGame(twoReady, false, true, out _), "Non-host cannot start match");

        var fourReady = new List<LobbyMemberState>
        {
            new LobbyMemberState(0, 100, "Host", true, true),
            new LobbyMemberState(1, 101, "P2", false, true),
            new LobbyMemberState(2, 102, "P3", false, true),
            new LobbyMemberState(3, 103, "P4", false, true)
        };
        Assert(LobbyRules.CanStartGame(fourReady, true, false, out _), "Standard mode allows 4 ready players");
        fourReady[3].IsReady = false;
        Assert(!LobbyRules.CanStartGame(fourReady, true, false, out _), "Blocks start when any player is not ready");

        var sixReady = new List<LobbyMemberState>();
        for (ulong i = 0; i < 6; i++)
        {
            sixReady.Add(new LobbyMemberState(i, 200 + i, $"P{i}", i == 0, true));
        }
        Assert(LobbyRules.CanStartGame(sixReady, true, false, out _), "Standard mode allows 6 ready players");
        sixReady.Add(new LobbyMemberState(6, 206, "P6", false, true));
        Assert(!LobbyRules.CanStartGame(sixReady, true, false, out _), "Blocks >6 players");

        // 4. Random matchmaking candidate filter
        var lobbies = new List<LobbySummary>
        {
            new LobbySummary(1, "OtherVer", 2, 6, true, "0.1.0"),
            new LobbySummary(2, "Private", 2, 6, false, NetworkConfig.LobbyVersionValue),
            new LobbySummary(3, "Full", 6, 6, true, NetworkConfig.LobbyVersionValue),
            new LobbySummary(4, "Valid", 3, 6, true, NetworkConfig.LobbyVersionValue)
        };
        var picked = LobbyRules.SelectRandomMatchCandidate(lobbies, NetworkConfig.LobbyVersionValue, new Random(42));
        Assert(picked != null && picked.LobbyId == 4, "Random match selects only valid public joinable matching-version lobby");

        // 5. RoleAssignmentCore (2 dev, 4, 5, 6 players)
        var core = new RoleAssignmentCore();
        foreach (int count in new[] { 4, 5, 6 })
        {
            var ids = new List<ulong>();
            for (ulong i = 0; i < (ulong)count; i++) ids.Add(i);

            core.AssignRoles(ids, new Random(count), allowEarlyTwoPlayerTest: false);
            int culpritCount = 0;
            for (int i = 0; i < count; i++)
            {
                if (core.GetRoleForClient(ids[i]) == PlayerRole.Culprit) culpritCount++;
            }
            Assert(culpritCount == 1, $"Exactly 1 culprit assigned for {count} players");
        }

        // Verify early 2-player dev mode
        core.AssignRoles(new ulong[] { 0, 1 }, new Random(7), allowEarlyTwoPlayerTest: true);
        Assert(core.AssignedCount == 2, "Early dev role assignment supports 2 players");

        // Verify both host and client can become culprit across runs
        bool hostWasCulprit = false;
        bool clientWasCulprit = false;
        var rng = new Random(12345);
        var fourIds = new ulong[] { 0, 1, 2, 3 };
        for (int trial = 0; trial < 100; trial++)
        {
            core.AssignRoles(fourIds, rng, allowEarlyTwoPlayerTest: false);
            if (core.IsCulpritServerOnly(0)) hostWasCulprit = true;
            if (core.IsCulpritServerOnly(1) || core.IsCulpritServerOnly(2) || core.IsCulpritServerOnly(3)) clientWasCulprit = true;
        }
        Assert(hostWasCulprit && clientWasCulprit, "Both host and client can be assigned as culprit");

        AssertThrows<InvalidOperationException>(() => core.AssignRoles(new ulong[] { 0, 0, 1, 2 }, rng), "Rejects duplicate client IDs");
        AssertThrows<InvalidOperationException>(() => core.AssignRoles(new ulong[] { 0, 1, 2 }, rng), "Rejects <4 players when early dev mode off");

        core.Reset();
        Assert(core.GetRoleForClient(0) == PlayerRole.Unassigned, "Reset clears assigned roles");

        Console.WriteLine($"SUMMARY: {_passed} passed, {_failed} failed");
        return _failed == 0 ? 0 : 1;
    }
}
