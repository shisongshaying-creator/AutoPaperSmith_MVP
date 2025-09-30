
import React, { useState, useEffect } from 'react'

const API = 'http://localhost:5199'

export default function App() {
  const [pluginName, setPluginName] = useState('HelloPlugin')
  const [packageName, setPackageName] = useState('com.example.hello')
  const [spec, setSpec] = useState('')
  const [jobId, setJobId] = useState(null)
  const [status, setStatus] = useState(null)
  const [logs, setLogs] = useState([])
  const [artifacts, setArtifacts] = useState([])

  // poll job status
  useEffect(() => {
    if (!jobId) return
    const iv = setInterval(async () => {
      const s = await fetch(`${API}/api/jobs/${jobId}`).then(r=>r.ok?r.json():null)
      const l = await fetch(`${API}/api/jobs/${jobId}/logs`).then(r=>r.ok?r.json():{logs:[]})
      const a = await fetch(`${API}/api/jobs/${jobId}/artifacts`).then(r=>r.ok?r.json():[])
      setStatus(s)
      setLogs(l.logs||[])
      setArtifacts(a||[])
      if (s && (s.status === 'Succeeded' || s.status === 'Failed')) clearInterval(iv)
    }, 800)
    return () => clearInterval(iv)
  }, [jobId])

  const start = async () => {
    setJobId(null)
    setStatus(null)
    setLogs([])
    setArtifacts([])
    const res = await fetch(`${API}/api/jobs`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ pluginName, packageName, spec })
    }).then(r=>r.json())
    setJobId(res.jobId)
  }

  const percent = status?.percent ?? 0
  const step = status?.step ?? 'Idle'
  const state = status?.status ?? 'Idle'

  return (
    <div style={{fontFamily:'system-ui,Segoe UI,Arial', padding:'24px', maxWidth:900, margin:'0 auto'}}>
      <h1>AutoPaperSmith MVP</h1>
      <p>Paper 1.20.1 用の最小プラグインを自動生成して Jar 化します（オフライン寄り）。</p>

      <section style={{display:'grid', gap:12, gridTemplateColumns:'1fr 1fr'}}>
        <div>
          <label>Plugin Name</label>
          <input value={pluginName} onChange={e=>setPluginName(e.target.value)}
                 style={{width:'100%', padding:8}}/>
        </div>
        <div>
          <label>Package Name</label>
          <input value={packageName} onChange={e=>setPackageName(e.target.value)}
                 style={{width:'100%', padding:8}}/>
        </div>
      </section>

      <div style={{marginTop:12}}>
        <label>Spec（自由記述 / MVPでは未使用でもOK）</label>
        <textarea value={spec} onChange={e=>setSpec(e.target.value)}
                  rows={6} style={{width:'100%', padding:8}}/>
      </div>

      <button onClick={start} style={{marginTop:12, padding:'10px 16px', fontWeight:600}}>生成</button>

      <div style={{marginTop:24}}>
        <div style={{height:16, background:'#eee', borderRadius:8}}>
          <div style={{width:`${percent}%`, height:16, background:'#5aa469', borderRadius:8}}/>
        </div>
        <div style={{marginTop:6, fontSize:14}}>
          状態: <b>{state}</b> / ステップ: <b>{step}</b> / 進捗: <b>{percent}%</b>
        </div>
      </div>

      <h3 style={{marginTop:24}}>Logs</h3>
      <pre style={{background:'#111', color:'#0f0', padding:12, height:240, overflow:'auto'}}>
        {logs.join('\n')}
      </pre>

      <h3>Artifacts</h3>
      <ul>
        {artifacts.map(f => (
          <li key={f}>
            <a href={`${API}/api/jobs/${jobId}/download/${encodeURIComponent(f)}`}>
              {f}
            </a>
          </li>
        ))}
      </ul>
    </div>
  )
}
