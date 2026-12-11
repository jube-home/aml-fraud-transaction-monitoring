{{- define "jube.fullname" -}}
{{- printf "%s-jube" .Release.Name | trunc 50 | trimSuffix "-" -}}
{{- end -}}

{{- define "jube.labels" -}}
app.kubernetes.io/name: jube
app.kubernetes.io/instance: {{ .Release.Name }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
helm.sh/chart: {{ printf "%s-%s" .Chart.Name .Chart.Version }}
{{- end -}}

{{- define "jube.secretName" -}}
{{- if .Values.secrets.existingSecret -}}{{ .Values.secrets.existingSecret }}{{- else -}}{{ include "jube.fullname" . }}-secrets{{- end -}}
{{- end -}}

{{- define "jube.connection" -}}
{{- $p := .postgres -}}
{{- $searchPath := "" -}}
{{- if $p.searchPath -}}{{- $searchPath = printf "Search Path=%s;" $p.searchPath -}}{{- end -}}
{{- printf "Host=%s;Port=%v;Database=%s;%sUsername=%s;Password=[@%s@];%s" .host .port $p.database $searchPath .user .secret $p.poolOptions -}}
{{- end -}}

{{- define "jube.allowedHosts" -}}
{{- $fullname := include "jube.fullname" . -}}
{{- $hosts := list "localhost" "127.0.0.1" "[::1]" (urlParse .Values.publicUrl).hostname -}}
{{- range $role := list "ui" "api" "jobs" -}}
{{- $hosts = append $hosts (printf "%s-%s" $fullname $role) -}}
{{- end -}}
{{- if .Values.ingress.enabled -}}
{{- $hosts = append $hosts .Values.ingress.host -}}
{{- end -}}
{{- join ";" (uniq (concat $hosts .Values.allowedHosts)) -}}
{{- end -}}
