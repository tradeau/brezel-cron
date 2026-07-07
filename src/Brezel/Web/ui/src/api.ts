export interface Job {
  name: string;
  schedule: string;
  next_run: string;
  last_exit_code: number | null;
  last_duration_ms: number | null;
  last_started_at: string | null;
}

export interface RunRecord {
  name: string;
  started_at: string;
  duration_ms: number;
  exit_code: number;
}

export async function fetchJobs(): Promise<Job[]> {
  const r = await fetch('/api/jobs');
  if (!r.ok) throw new Error(`jobs: ${r.status}`);
  return r.json() as Promise<Job[]>;
}

export async function fetchRuns(n = 50): Promise<RunRecord[]> {
  const r = await fetch(`/api/runs?n=${n}`);
  if (!r.ok) throw new Error(`runs: ${r.status}`);
  return r.json() as Promise<RunRecord[]>;
}

export async function triggerJob(name: string): Promise<void> {
  const r = await fetch(`/api/jobs/${encodeURIComponent(name)}/trigger`, { method: 'POST' });
  if (!r.ok) throw new Error(`trigger ${name}: ${r.status}`);
}
