# 날씨 한눈에 Windows 알림

매일 지정한 시각에 [날씨 한눈에](https://weather-iot-tawny.vercel.app/)에서 선택한 지역의 날씨를 받아 팝업으로 표시합니다.

## 사용 방법

1. `WeatherAlarm.exe`를 실행하고 지역과 알림 시각을 선택합니다. 시간은 한국 기준입니다.
2. **지금 테스트**로 날씨가 표시되는지 확인한 뒤 **매일 알림 저장**을 누릅니다.
3. 창을 닫아도 알림이 켜져 있으면 트레이에 남습니다. 설정을 다시 열려면 트레이 아이콘을 두 번 클릭합니다.

예약은 한 건만 저장됩니다. PC가 꺼져 있거나 절전 중이면 해당 시각의 알림은 건너뜁니다. 재부팅 후에는 프로그램을 다시 실행해야 합니다.

## 빌드

.NET Framework 4.8이 설치된 64비트 Windows에서 명령 프롬프트로 이 폴더를 열고 실행합니다.

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /codepage:65001 /target:winexe /r:System.Net.Http.dll /r:System.Web.Extensions.dll WeatherAlarm.cs
```

같은 폴더에 `WeatherAlarm.exe`가 생성됩니다.
