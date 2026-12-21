import {cities,url,summarize} from '../../../lib/weather.mjs'
export async function GET(request){
 const id=new URL(request.url).searchParams.get('city')??'chungju'
 if(!Object.hasOwn(cities,id))return Response.json({error:'지원하지 않는 지역입니다.'},{status:400})
 try{
  const r=await fetch(url(id),{next:{revalidate:300},signal:AbortSignal.timeout(7500)})
  if(!r.ok)throw Error(String(r.status))
  return Response.json(summarize(id,await r.json()),{headers:{'Cache-Control':'no-store'}})
 }catch{return Response.json({error:'예보를 불러오지 못했습니다.'},{status:502})}
}
