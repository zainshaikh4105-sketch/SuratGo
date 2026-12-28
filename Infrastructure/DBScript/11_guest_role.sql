-- Role for visitors who press "Continue as Guest". Safe to run again.
INSERT INTO aspnet_roles (id, name, normalized_name, concurrency_stamp) VALUES
    ('a1f0c2e4-0000-4000-8000-000000000003', 'Guest', 'GUEST', 'a1f0c2e4-0000-4000-8000-000000000003')
ON CONFLICT (normalized_name) DO NOTHING;
