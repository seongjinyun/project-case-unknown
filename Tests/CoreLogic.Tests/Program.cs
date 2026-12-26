using System;
using System.Collections.Generic;
using CaseUnknown.CaseSystem;
using CaseUnknown.Chat;
using CaseUnknown.Horror;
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

        core.AssignRoles(new ulong[] { 0, 1 }, new Random(7), allowEarlyTwoPlayerTest: true);
        Assert(core.AssignedCount == 2, "Early dev role assignment supports 2 players");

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

        // 6. LocalTestConfig (Editor Host vs Build Client & Steam collision check)
        var editorOpts = LocalTestConfig.ParseArgs(Array.Empty<string>(), isEditor: true);
        Assert(editorOpts.Role == InstanceLaunchRole.Host && editorOpts.TestMode == NetworkTestMode.LocalLoopback, "Editor defaults to Host in LocalLoopback mode");

        var clientOpts = LocalTestConfig.ParseArgs(
            new[] { "--role=client", "--test-mode=local", "--instance-id=build client/1", "--port=7788" },
            isEditor: false);
        Assert(clientOpts.Role == InstanceLaunchRole.Client && clientOpts.Port == 7788, "CLI overrides client role and port");
        Assert(clientOpts.InstanceId == "build_client_1", "InstanceId is sanitized for log paths");

        var ts = new DateTime(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
        string hostLog = LocalTestConfig.BuildInstanceLogFilePath(editorOpts, ts);
        string clientLog = LocalTestConfig.BuildInstanceLogFilePath(clientOpts, ts);
        Assert(hostLog != clientLog, "Host and Client use separate instance log files");

        Assert(LocalTestConfig.HasSteamAccountCollisionRisk(76561198000000001UL, 76561198000000001UL, NetworkTestMode.SteamAppId480),
            "Detects same-account collision in Steam480 mode");
        Assert(!LocalTestConfig.HasSteamAccountCollisionRisk(76561198000000001UL, 76561198000000001UL, NetworkTestMode.LocalLoopback),
            "No Steam collision in LocalLoopback mode");

        // 7. ChatRoutingRules
        Assert(ChatRoutingRules.IsValidMessage("Hello"), "Accepts valid chat message");
        Assert(!ChatRoutingRules.IsValidMessage("   "), "Rejects blank chat message");
        Assert(!ChatRoutingRules.IsValidMessage(new string('a', ChatRoutingRules.MaxMessageLength + 1)), "Rejects overly long chat message");

        ulong[] whisperPair = ChatRoutingRules.ResolveWhisperRecipients(0UL, 3UL);
        Assert(whisperPair.Length == 2 && whisperPair[0] == 0UL && whisperPair[1] == 3UL,
            "Whisper routes ONLY to sender and target");

        // 8. CaseGeneratorAndValidator (truth-first + public solvability)
        var template = CaseGeneratorAndValidator.CreateDefaultManorTemplate();
        var truth = CaseGeneratorAndValidator.GenerateCase("case-001", template, 2UL, new ulong[] { 0UL, 1UL, 3UL });
        var validation = CaseGeneratorAndValidator.ValidateCase(truth, new ulong[] { 0UL, 1UL, 2UL, 3UL });
        Assert(validation.IsValid, "Generated manor case passes contradiction & solvability validation");
        var npcCulpritCheck = CaseGeneratorAndValidator.ValidateCase(truth, new ulong[] { 0UL, 1UL, 3UL });
        Assert(!npcCulpritCheck.IsValid, "Validation rejects culprit not in active player list (NPC cannot be culprit)");

        // 9. EvidenceTamperService (culprit-only, cap, cooldown, residue clue)
        var tamper = new EvidenceTamperService(maxTampers: 1, cooldownSeconds: 45);
        var now = new DateTime(2026, 12, 26, 16, 0, 0, DateTimeKind.Utc);
        var invAttempt = tamper.TryTamperEvidence(truth, 0UL, "ev_pub_fuse_log", now);
        Assert(!invAttempt.Succeeded, "Investigator cannot tamper with evidence");
        var culpritAttempt = tamper.TryTamperEvidence(truth, 2UL, "ev_pub_fuse_log", now);
        Assert(culpritAttempt.Succeeded && culpritAttempt.SpawnedResidue != null && culpritAttempt.SpawnedResidue.Visibility == EvidenceVisibility.Public,
            "Culprit tamper succeeds and spawns public residue clue");
        var capAttempt = tamper.TryTamperEvidence(truth, 2UL, "ev_pub_fuse_log", now.AddSeconds(60));
        Assert(!capAttempt.Succeeded, "Tamper enforces max tamper cap");

        // 10. VotingSystem (90s final vote, 30s tie-break revote, win conditions)
        var voting = new VotingSystem();
        var players = new ulong[] { 0UL, 1UL, 2UL, 3UL };
        voting.StartFinalVote(players);
        voting.SubmitVote(0UL, 2UL);
        voting.SubmitVote(1UL, 2UL);
        voting.SubmitVote(2UL, 1UL);
        voting.SubmitVote(3UL, 1UL);
        var tieRes = voting.Resolve(culpritClientId: 2UL);
        Assert(tieRes.Outcome == VoteOutcomeType.TieBreakRequired && tieRes.TiedCandidateIds.Count == 2,
            "Tie on final vote triggers tie-break revote");

        voting.StartTieBreakVote(players, tieRes.TiedCandidateIds);
        voting.SubmitVote(0UL, 2UL);
        voting.SubmitVote(1UL, 2UL);
        voting.SubmitVote(2UL, 1UL);
        voting.SubmitVote(3UL, 1UL);
        Assert(voting.Resolve(2UL).Outcome == VoteOutcomeType.CulpritWinsTieAfterRevote,
            "Tie after revote gives Culprit the win");

        voting.StartFinalVote(players);
        voting.SubmitVote(0UL, 2UL);
        voting.SubmitVote(1UL, 2UL);
        voting.SubmitVote(3UL, 2UL);
        Assert(voting.Resolve(2UL).Outcome == VoteOutcomeType.InvestigatorsWin,
            "Correct culprit accusation gives Investigators the win");

        Assert(voting.Resolve(2UL, timedOut: true).Outcome == VoteOutcomeType.CulpritWinsTimeout,
            "Timeout gives Culprit the win");

        // 11. 호러 이벤트 스케줄러 (공정성 보장)
        var horror = new HorrorEventScheduler();
        var sharedEv = horror.TriggerSharedEvent(HorrorEventKind.LightingFlicker, "fuse_room", now);
        var hallEv = horror.TriggerPlayerSpecificEvent(1UL, "corridor", now);
        Assert(!sharedEv.AltersEvidenceTruth && !hallEv.AltersEvidenceTruth && horror.EventLog.Count == 2,
            "Horror events log cleanly and never alter evidence truth");

        // 12. 개인 메모 로컬 저장소 (네트워크 미전송)
        string tempMemoPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"cu_memo_test_{Guid.NewGuid():N}.txt");
        var memoStore = new LocalMemoStore(tempMemoPath);
        Assert(!memoStore.AddEntry("   "), "Rejects blank memo entry");
        Assert(memoStore.AddEntry("22:15 퓨즈실 근처 발소리"), "Saves valid local memo entry");
        var reloadedStore = new LocalMemoStore(tempMemoPath);
        reloadedStore.LoadFromDisk();
        Assert(reloadedStore.Entries.Count == 1 && reloadedStore.Entries[0] == "22:15 퓨즈실 근처 발소리",
            "Reloads local memo entry from disk");
        reloadedStore.Clear();
        Assert(!System.IO.File.Exists(tempMemoPath) && reloadedStore.Entries.Count == 0,
            "Clear removes local memo file and entries");

        Console.WriteLine($"SUMMARY: {_passed} passed, {_failed} failed");
        return _failed == 0 ? 0 : 1;
    }
}
