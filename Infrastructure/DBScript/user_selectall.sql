-- Admin > User Management: every user and guest, last visit first. Passwords are never returned.
-- SELECT user_selectall();
CREATE OR REPLACE FUNCTION public.user_selectall()
    RETURNS jsonb
    LANGUAGE sql
    STABLE
AS $BODY$
    SELECT COALESCE(jsonb_agg(x ORDER BY x.last_login_date DESC NULLS LAST, x.user_id DESC), '[]'::jsonb)
      FROM (
        SELECT u.id, u.user_id,
               CASE WHEN u.password IS NULL THEN u.name || ' #' || u.user_id ELSE u.name END AS name,
               CASE WHEN u.password IS NULL THEN NULL ELSE u.email END AS email,
               u.phone,
               (SELECT r.name FROM aspnet_user_roles ur JOIN aspnet_roles r ON r.id = ur.role_id
                 WHERE ur.user_id = u.id ORDER BY r.name LIMIT 1) AS role,
               u.password IS NULL AS is_guest,
               u.is_active, u.created_date, u.last_login_date
          FROM aspnet_users u
      ) x;
$BODY$;
