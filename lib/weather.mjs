export const cities={
 chungju:['충주',36.991,127.926],seoul:['서울',37.5665,126.978],paju:['파주',37.76,126.78],
 busan:['부산',35.18,129.076],incheon:['인천',37.456,126.705],daejeon:['대전',36.35,127.38],
 cheongju:['청주',36.64,127.49],daegu:['대구',35.87,128.6],gwangju:['광주',35.16,126.85],
 jeju:['제주',33.5,126.53],suwon:['수원',37.26,127.03],gangneung:['강릉',37.75,128.88]
}
export function url(id){
 const [,latitude,longitude]=cities[id]
 return 'https://api.open-meteo.com/v1/forecast?'+new URLSearchParams({
 latitude,longitude,timezone:'Asia/Seoul',forecast_days:2,wind_speed_unit:'ms',
 current:'temperature_2m,apparent_temperature,relative_humidity_2m,weather_code,wind_speed_10m,is_day',
 hourly:'temperature_2m,precipitation_probability,weather_code'})
}
export function sky(code){
 if(code===0)return '맑음'
 if(code===1)return '대체로 맑음'
 if(code===2)return '구름 조금'
 if(code===3)return '흐림'
 if([45,48].includes(code))return '안개'
 if([71,73,75,77,85,86].includes(code))return '눈'
 if(code>=95)return '뇌우'
 if(code>=51 && code<=57)return '이슬비'
 return code>=61?'비':'정보 없음'
}
export function summarize(id,{current:c,hourly:h}){
 if(!c?.time || !Number.isFinite(c.temperature_2m)) throw Error('현재 기온 누락')
 const hours=h.time.map((time,i)=>({time,temp:h.temperature_2m[i],rain:h.precipitation_probability[i],sky:sky(h.weather_code[i])}))
 .filter(x=>x.time>c.time).slice(0,12)
 if(hours.length!==12)throw Error('시간별 예보 누락')
 const tips=[]
 const wet=hours.slice(0,6).find(x=>x.rain>=60)
 if(c.weather_code>=51) tips.push('지금 강수가 있어요. 우산을 챙기세요.')
 else if(wet)tips.push(wet.time.slice(11,13)+'시 강수 확률이 '+wet.rain+'%예요. 우산을 챙기세요.')
 const t=c.apparent_temperature
 if(Number.isFinite(t)){
 if(t<=0)tips.push('체감온도가 영하권이거나 0°C예요. 두꺼운 외투를 추천해요.')
 else if(t<12)tips.push('쌀쌀한 날씨예요. 겉옷을 챙기세요.')
 else if(t>=28)tips.push('더운 날씨예요. 가벼운 옷을 추천해요.')
 }
 if(c.wind_speed_10m>=8)tips.push('바람이 강해요. 바람막이를 챙기세요.')
 if(!tips.length)tips.push('외출 전에 시간별 기온과 강수 확률을 확인하세요.')
 return {city:cities[id][0],current:c,sky:sky(c.weather_code),hours,tips,message:cities[id][0]+' '+sky(c.weather_code)+' '+c.temperature_2m+'°C. '+tips.join(' ')}
}
