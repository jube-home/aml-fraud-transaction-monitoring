DO $seed$
DECLARE
    v_start timestamp := date_trunc('minute', now() at time zone 'utc') - interval '1 day';
BEGIN
    IF pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationRespOrchestratorHistory') THEN
        RETURN;
    END IF;

    IF EXISTS (SELECT 1 FROM "RespOrchestratorQuorum" q WHERE q."ClusterName" = 'demonstration') THEN
        RETURN;
    END IF;

    INSERT INTO "RespOrchestratorQuorum" ("CreatedDate", "Instance", "ClusterName", "Enabled", "TopologyKindId", "ModeId",
        "IsLeader", "LeaderInstance", "Term", "EtcdReachable", "EtcdMembersConfigured", "EtcdMembersHealthy", "EtcdQuorumMet",
        "ObserverRoster", "ObserversLive", "ObserverQuorumRequired", "ObserverQuorumBasisId", "ObserverQuorumMet",
        "ObserversReportingPrimaryUnreachable", "PrimaryEndpoint", "PrimaryReachable", "EvidenceId", "NodesConfigured",
        "NodesReachable", "ReplicasAttached", "RedundancyId", "MaximumReplicaLagBytes", "CandidateEndpoint", "QuorumStateId")
    SELECT v_start + s.at * interval '1 second', 'demonstration-app-' || i.number, 'demonstration', true, 2, 1,
        i.number = 1, 'demonstration-app-1', 1042, true, 5, 5, true,
        3, 3, 2, 1, true,
        s.reports, s.primary_endpoint, s.reachable, s.evidence, 4,
        s.nodes, s.replicas, s.redundancy, s.lag, s.candidate, s.state
    FROM (VALUES
        (0::numeric,   0, 'resp1:6379', true,  NULL::integer, 4, 3, 1, 0::bigint,       'resp2:6379', 1),
        (60,           0, 'resp1:6379', true,  NULL,          4, 3, 1, 2048,            'resp2:6379', 1),
        (120,          0, 'resp1:6379', true,  NULL,          4, 3, 1, 0,               'resp2:6379', 1),
        (180,          0, 'resp1:6379', true,  NULL,          4, 3, 1, 8192,            'resp2:6379', 1),
        (240,          0, 'resp1:6379', true,  NULL,          4, 3, 1, 4096,            'resp2:6379', 1),
        (300.100,      3, 'resp1:6379', false, 1,             3, 0, 4, NULL,            'resp2:6379', 3),
        (301.000,      0, 'resp2:6379', true,  NULL,          3, 2, 2, 12288,           'resp3:6379', 2),
        (360,          0, 'resp2:6379', true,  NULL,          3, 2, 2, 0,               'resp3:6379', 2),
        (420,          0, 'resp2:6379', true,  NULL,          3, 2, 2, 0,               'resp3:6379', 2),
        (481,          0, 'resp2:6379', true,  NULL,          4, 3, 1, 2310144,         'resp3:6379', 1),
        (540,          0, 'resp2:6379', true,  NULL,          4, 3, 1, 0,               'resp3:6379', 1),
        (780,          0, 'resp2:6379', true,  NULL,          4, 3, 1, 0,               'resp3:6379', 1),
        (1020,         0, 'resp2:6379', true,  NULL,          4, 3, 1, 1024,            'resp3:6379', 1),
        (1440,         0, 'resp2:6379', true,  NULL,          4, 3, 1, 0,               'resp3:6379', 1)
    ) AS s(at, reports, primary_endpoint, reachable, evidence, nodes, replicas, redundancy, lag, candidate, state)
    CROSS JOIN generate_series(1, 3) AS i(number);

    INSERT INTO "RespOrchestratorQuorum" ("CreatedDate", "Instance", "ClusterName", "Enabled", "TopologyKindId", "ModeId",
        "IsLeader", "LeaderInstance", "Term", "EtcdReachable", "EtcdMembersConfigured", "EtcdMembersHealthy", "EtcdQuorumMet",
        "ObserverRoster", "ObserversLive", "ObserverQuorumRequired", "ObserverQuorumBasisId", "ObserverQuorumMet",
        "ObserversReportingPrimaryUnreachable", "PrimaryEndpoint", "PrimaryReachable", "EvidenceId", "NodesConfigured",
        "NodesReachable", "ReplicasAttached", "RedundancyId", "MaximumReplicaLagBytes", "CandidateEndpoint", "QuorumStateId")
    SELECT v_start + s.at * interval '1 second', s.instance, 'demonstration', true, 2, 1,
        s.leader, s.leader_instance, s.term, s.etcd, 5, s.members, s.etcd,
        s.roster, s.live, s.required, s.basis, s.met,
        0, 'resp2:6379', true, NULL, 4,
        4, 3, 1, 0, 'resp3:6379', s.state
    FROM (VALUES
        (840, 'demonstration-app-1', true,  'demonstration-app-1', 1042::bigint, true,  5, 3, 3, 2, 1, true,  1),
        (840, 'demonstration-app-2', false, 'demonstration-app-1', 1042,         true,  5, 3, 3, 2, 1, true,  1),
        (840, 'demonstration-app-3', false, NULL,                  NULL,         false, 0, 3, 0, 2, 1, false, 3),
        (870, 'demonstration-app-3', false, 'demonstration-app-1', 1042,         true,  5, 3, 3, 2, 1, true,  1),
        (1200, 'demonstration-app-1', true,  'demonstration-app-1', 1042,        true,  5, 4, 2, 3, 2, true,  2),
        (1200, 'demonstration-app-2', false, 'demonstration-app-1', 1042,        true,  5, 4, 2, 3, 2, true,  2),
        (1265, 'demonstration-app-1', true,  'demonstration-app-1', 1042,        true,  5, 2, 2, 2, 1, true,  1),
        (1265, 'demonstration-app-2', false, 'demonstration-app-1', 1042,        true,  5, 2, 2, 2, 1, true,  1)
    ) AS s(at, instance, leader, leader_instance, term, etcd, members, roster, live, required, basis, met, state);

    INSERT INTO "RespOrchestratorStatus" ("CreatedDate", "Instance", "ClusterName", "Term", "NodeEndpoint", "NodeKey", "RoleId",
        "Reachable", "Generation", "ReplicationOffset", "LagBytes", "PrimaryLinkUp")
    SELECT v_start + s.at * interval '1 second', 'demonstration-app-1', 'demonstration', 1042, n.endpoint, n.key, s.role,
        s.reachable, s.generation, s.replication_offset, s.lag, s.link
    FROM (VALUES
        (240, 1, 1, true,  1::bigint, 48100000::bigint, NULL::bigint, NULL::boolean),
        (240, 2, 2, true,  1,         48097952,         2048,         true),
        (240, 3, 2, true,  1,         48095904,         4096,         true),
        (240, 4, 2, true,  1,         48095904,         4096,         true),
        (299, 1, 1, true,  1,         48216000,         NULL,         NULL),
        (299, 2, 2, true,  1,         48211904,         4096,         true),
        (299, 3, 2, true,  1,         48199712,         16288,        true),
        (299, 4, 2, true,  1,         48195616,         20384,        true),
        (330, 1, 4, false, NULL,      NULL,             NULL,         NULL),
        (330, 2, 1, true,  2,         48244600,         NULL,         NULL),
        (330, 3, 2, true,  2,         48244600,         0,            true),
        (330, 4, 2, true,  2,         48232312,         12288,        true),
        (495, 1, 2, true,  2,         46290000,         2310144,      true),
        (495, 2, 1, true,  2,         48600144,         NULL,         NULL),
        (495, 3, 2, true,  2,         48600144,         0,            true),
        (495, 4, 2, true,  2,         48600144,         0,            true),
        (540, 1, 2, true,  2,         48700000,         0,            true),
        (540, 2, 1, true,  2,         48700000,         NULL,         NULL),
        (540, 3, 2, true,  2,         48700000,         0,            true),
        (540, 4, 2, true,  2,         48700000,         0,            true)
    ) AS s(at, node, role, reachable, generation, replication_offset, lag, link)
    JOIN (VALUES
        (1, 'resp1:6379', 'e1393f4e62cf97164ccb5309f492bdc718c50c54'),
        (2, 'resp2:6379', '8bc030ca3fca91064458cd552003fc865aa92158'),
        (3, 'resp3:6379', '4f0c2a9d7b8e41d6a5c3e2f1908b7a6d5c4e3f21'),
        (4, 'resp4:6379', 'b7d91e5a3c4f48029ad6e1f72c0b8954d3a6e7c8')
    ) AS n(node, endpoint, key) ON n.node = s.node;

    INSERT INTO "RespOrchestratorEvent" ("OccurredDate", "Instance", "ClusterName", "Term", "EventTypeId", "NodeEndpoint",
        "PreviousValue", "NewValue", "PartyId", "EvidenceId", "DegradedQuorum", "CandidateOffset", "LastPrimaryOffset",
        "EstimatedLossBytes", "Detail")
    SELECT v_start + s.at * interval '1 second', s.instance, 'demonstration', s.term, s.event_type, s.node, s.previous_value,
        s.new_value, s.party, s.evidence, s.degraded, s.candidate_offset, s.primary_offset, s.loss, s.detail
    FROM (VALUES
        (0::numeric, 'demonstration-app-1', 1042::bigint, 1, NULL::text, NULL::text, 'demonstration-app-1', NULL::integer, NULL::integer, false,
            NULL::bigint, NULL::bigint, NULL::bigint, 'This instance holds the leader key'),
        (300.100, 'demonstration-app-1', 1042, 19, 'resp1:6379', 'Full', 'NoPrimary', 4, NULL, false,
            NULL, NULL, NULL, 'The primary does not answer and the links of its replicas are down'),
        (300.600, 'demonstration-app-1', 1042, 6, 'resp2:6379', 'resp1:6379', 'resp2:6379', NULL, 1, false,
            48211904, 48216000, 4096, 'The process of the primary was killed'),
        (300.780, 'demonstration-app-1', 1042, 7, 'resp2:6379', 'resp1:6379', 'resp2:6379', NULL, 1, false,
            48211904, 48216000, 4096, 'The replica with the highest offset was promoted'),
        (301.000, 'demonstration-app-1', 1042, 18, 'resp1:6379', 'NoPrimary', 'Degraded', 4, NULL, false,
            NULL, NULL, NULL, 'Two of three replicas are attached'),
        (480, 'demonstration-app-1', 1042, 13, 'resp1:6379', NULL, 'resp2:6379', NULL, NULL, false,
            NULL, NULL, NULL, 'The old primary returned and was attached as a replica'),
        (482, 'demonstration-app-1', 1042, 20, NULL, 'Degraded', 'Full', 4, NULL, false,
            NULL, NULL, NULL, 'Every configured replica is attached'),
        (495, 'demonstration-app-1', 1042, 14, 'resp1:6379', NULL, '2310144', 4, NULL, false,
            NULL, NULL, NULL, 'Replica lag above the warning level while it resynchronises'),
        (840, 'demonstration-app-3', NULL, 19, NULL, 'Healthy', 'Lost', 1, NULL, false,
            NULL, NULL, NULL, 'This instance cannot reach etcd'),
        (870, 'demonstration-app-3', 1042, 20, NULL, 'Lost', 'Healthy', 1, NULL, false,
            NULL, NULL, NULL, 'This instance reached etcd again'),
        (1200, 'demonstration-app-1', 1042, 18, NULL, 'Healthy', 'Degraded', 2, NULL, true,
            NULL, NULL, NULL, 'Two of the four instances in the roster are live'),
        (1262, 'demonstration-app-1', 1042, 21, NULL, 'demonstration-app-3', NULL, 2, NULL, false,
            NULL, NULL, NULL, 'The instance vanished without notice and left the roster'),
        (1262.5, 'demonstration-app-1', 1042, 21, NULL, 'demonstration-app-4', NULL, 2, NULL, false,
            NULL, NULL, NULL, 'The instance vanished without notice and left the roster'),
        (1265, 'demonstration-app-1', 1042, 20, NULL, 'Degraded', 'Healthy', 2, NULL, false,
            NULL, NULL, NULL, 'The live instances are a majority of the roster')
    ) AS s(at, instance, term, event_type, node, previous_value, new_value, party, evidence, degraded, candidate_offset,
        primary_offset, loss, detail);
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationRespOrchestratorHistory');
