import json
import subprocess
import sys

COLUMNS = """
select c.table_name, string_agg(format('%I', c.column_name), ',' order by c.column_name)
from information_schema.columns c join information_schema.tables t
  on t.table_schema = c.table_schema and t.table_name = c.table_name and t.table_type = 'BASE TABLE'
where c.table_schema = 'public'
  and c.data_type not like 'timestamp%' and c.data_type not in ('uuid', 'bytea', 'tsvector', 'USER-DEFINED')
  and c.column_name <> 'Id' and not (c.column_name like '%Id' and c.data_type in ('integer', 'bigint', 'smallint'))
  and c.column_name not in ('Version', 'Hash', 'ContentHash', 'Content', 'ProcessId')
group by 1 order by 1
"""


def psql(database, sql):
    return subprocess.run(["docker", "exec", "-i", "postgres-upgrade", "psql", "-U", "postgres", "-qtAX", "-F", "\t",
                           "-v", "ON_ERROR_STOP=1", "-d", database], input=sql, capture_output=True, text=True,
                          check=True).stdout


def digest(database):
    tables = [line.split("\t") for line in psql(database, COLUMNS).splitlines() if line]
    queries = [f"""select '{table}', count(*), coalesce(md5(string_agg(md5(row({columns})::text), ',' order by md5(row({columns})::text))), '')
                   from "{table}";""" for table, columns in tables]
    out = {}
    for line in psql(database, "\n".join(queries)).splitlines():
        table, count, value = line.split("\t")
        out[table] = [int(count), value]
    return out


def main():
    left, right = digest(sys.argv[1]), digest(sys.argv[2])
    differences = {t: [left.get(t), right.get(t)] for t in sorted(set(left) | set(right)) if left.get(t) != right.get(t)}
    print(json.dumps({"tables": len(left), "differences": differences}, indent=1))
    sys.exit(1 if differences else 0)


if __name__ == "__main__":
    main()
