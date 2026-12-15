update "CaseWorkflowDisplay" d
set "Html" =
        replace(d."Html", '<div style=''font-size:30px''>', '<div class="text-3xl font-semibold">')
where d."Html" like '%<div style=''font-size:30px''>%'
  and coalesce(d."Deleted", 0) = 0
  and pg_temp.seed_is_as_seeded('CaseWorkflowDisplay', d."Guid");

SELECT pg_temp.seed_done('jube-seed:Seed:ConvertSeededDisplayInlineStyleToClass');
