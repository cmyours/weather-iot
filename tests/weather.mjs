import test from 'node:test'
import assert from 'node:assert/strict'
import {sample} from '../lib/sample.mjs'
import {summarize,url} from '../lib/weather.mjs'
import {GET} from '../app/api/weather/route.js'
test('12 hours and umbrella',()=>{
 const result=summarize('chungju',sample)
 assert.equal(result.hours.length,12)
 assert.match(result.message,/15시.*60%.*우산/)
 assert.equal(new URL(url('seoul')).searchParams.get('timezone'),'Asia/Seoul')
})
test('midnight wind cold no rain',()=>{
 const d=structuredClone(sample)
 d.current.time='2026-12-21T23:45'
 d.current.wind_speed_10m=9
 d.current.apparent_temperature=-4
 d.hourly.time=d.hourly.time.map((_,i)=>'2026-12-22T'+String(i).padStart(2,'0')+':00')
 d.hourly.precipitation_probability.fill(0)
 const r=summarize('seoul',d)
 assert.match(r.message,/외투.*바람막이/)
 assert.doesNotMatch(r.message,/우산/)
})
test('reject unsupported city',async()=>assert.equal((await GET(new Request('http://localhost/api/weather?city=constructor'))).status,400))
test('upstream failure',async t=>{
 t.mock.method(globalThis,'fetch',async()=>new Response(null,{status:503}))
 assert.equal((await GET(new Request('http://localhost/api/weather'))).status,502)
})
test('mock API success',async t=>{
 t.mock.method(globalThis,'fetch',async()=>Response.json(sample))
 const r=await GET(new Request('http://localhost/api/weather?city=paju'))
 assert.equal((await r.json()).city,'파주')
})

test('default city is Seoul',async t=>{
 t.mock.method(globalThis,'fetch',async()=>Response.json(sample))
 const r=await GET(new Request('http://localhost/api/weather'))
 assert.equal((await r.json()).city,'서울')
})
