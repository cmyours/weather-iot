'use client'
import {useEffect,useState} from 'react'
import {cities,summarize,url} from '../lib/weather.mjs'
import {sample} from '../lib/sample.mjs'

export default function Page(){
 const [city,choose]=useState('chungju')
 const [demo,setDemo]=useState(false)
 const [nonce,refresh]=useState(0)
 const [data,set]=useState(null)
 const [error,fail]=useState(false)
 const [busy,wait]=useState(true)
 useEffect(()=>{
  if(demo){set(summarize(city,sample));wait(false);fail(false);return}
  const controller=new AbortController()
  async function load(){
   wait(true)
   const signal=controller.signal
   try{
    let value
    try{
     const r=await fetch('/api/weather?city='+city,{signal,cache:'no-store'})
     if(!r.ok)throw Error()
     value=await r.json()
    }catch{
     if(signal.aborted)return
     const r=await fetch(url(city),{signal:AbortSignal.any([signal,AbortSignal.timeout(8000)])})
     if(!r.ok)throw Error()
     value=summarize(city,await r.json())
    }
    if(!signal.aborted){set(value);fail(false)}
   }catch{if(!signal.aborted)fail(true)}
   finally{if(!signal.aborted)wait(false)}
  }
  load()
  const timer=setInterval(load,300000)
  return ()=>{controller.abort();clearInterval(timer)}
 },[city,nonce,demo])
 const c=data?.current
 const vals=data?.hours.map(x=>x.temp).filter(Number.isFinite)??[]
 const min=Math.min(...vals),range=Math.max(...vals)-min||1
 return <main>
 <header><h1><i/>날씨 한눈에</h1>
 <select aria-label="지역" disabled={demo} value={city} onChange={e=>{set(null);fail(false);choose(e.target.value)}}>
 {Object.entries(cities).map(([id,[name]])=><option key={id} value={id}>{name}</option>)}</select>
 <button disabled={busy&&!demo} onClick={()=>{if(demo){setDemo(false);set(null)}refresh(nonce+1)}}>{demo?'실제 날씨 보기':busy?'조회 중…':'새로고침'}</button></header>
 {demo&&<aside>시연용 예시 데이터 · 실제 날씨가 아닙니다</aside>}
 {error&&<aside>날씨를 갱신할 수 없어요. {data?'이전 조회 결과를 표시합니다.':'연결을 확인하고 새로고침해 주세요.'}</aside>}
 {!data&&<section>{busy?'지역별 예보를 가져오고 있어요.':'현재 기상 정보가 없습니다.'}</section>}
 {data&&<>
 <article className={!c.is_day?'night':c.weather_code>=3?'gray':''}>
 <div className="sun"/><div className="hill"/><div className="hill near"/>
 <div className="place">{data.city} · {c.time.slice(5,10).replace('-','월 ')}일 {c.time.slice(11)} 기준</div>
 <strong>{c.temperature_2m}°</strong><b>{data.sky}</b>
 <div className="stats">체감 {c.apparent_temperature??'–'}°C　 습도 {c.relative_humidity_2m??'–'}%　 풍속 {c.wind_speed_10m??'–'} m/s</div>
 </article>
 <section className="tips"><h2>외출 준비</h2><div>{data.tips.map(t=><p key={t}>{t}</p>)}</div></section>
 <section><h2>앞으로 12시간</h2><div className="scroll"><div className="chart">
 {data.hours.map(x=><div key={x.time}>
 <b>{x.time.slice(11,13)==='00'?'내일 0':Number(x.time.slice(11,13))}시</b>
 <div className="plot">{Number.isFinite(x.temp)?x.temp+'°':'–'}<span style={{height:(Number.isFinite(x.temp)?12+44*(x.temp-min)/range:0)+'px'}}/></div>
 <small>{x.sky}</small><em>{x.rain==null?'–':x.rain+'%'}</em></div>)}
 </div></div><footer>파란색은 강수 확률 · 기온 막대는 12시간 내 상대 높이</footer></section>
 </>}
 <footer>한국 시간 기준 · <a href="https://open-meteo.com/">Open-Meteo</a> 모델 자료 · 5분마다 조회
 {!demo&&<button onClick={()=>{set(null);setDemo(true)}}>예시 화면 보기</button>}</footer>
 </main>
}
