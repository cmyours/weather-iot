# 날씨 한눈에

외출 전에 우산이나 겉옷이 필요할지 확인하는 Next.js 웹 앱입니다. 서울을 비롯한 국내 12개 지역의 현재 날씨와 앞으로 12시간의 예보를 보여줍니다.

현재 비나 눈이 오거나 앞으로 6시간 안에 강수 확률이 60% 이상인 시간대가 있으면 우산을 추천합니다. 옷차림은 체감온도와 풍속을 기준으로 안내합니다.

## 로컬 실행

Node.js 24에서 테스트했습니다.

```sh
npm ci
npm run dev
```

브라우저에서 [localhost:3000](http://localhost:3000)을 엽니다.

기상 정보는 [Open-Meteo](https://open-meteo.com/)의 모델 데이터를 사용합니다([CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)). 페이지가 열려 있는 동안 5분마다 다시 조회합니다.
