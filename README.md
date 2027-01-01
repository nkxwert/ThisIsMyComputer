# 이게내컴퓨터다

게임 중 화면이 멈추거나 핑이 튈 때 PC 부하와 통신 지연을 같은 시간대에 비교하는 Windows 진단 도구입니다.

[최신 릴리스에서 EXE 다운로드](https://github.com/nkxwert/ThisIsMyComputer/releases/latest) · [사용 설명서](사용법.txt)

## 시작하기

1. Windows x64에서 실행하고 **종합 검사**를 누릅니다. 60초 후 보고서가 저장됩니다.
2. 게임이 멈췄다가 풀리면 **Ctrl + Alt + F8**을 누르고 30초간 더 실행합니다.
3. **기록 · 보고서**에서 같은 시간대의 CPU, RAM, 디스크와 공유기 및 외부 지연을 비교합니다.

## 측정 범위

통신 검사를 시작하면 공유기, Cloudflare, Google, 지정 서버(기본 mc.hypixel.net)에 연결합니다. 통신 중지 버튼으로 중단할 수 있습니다. 서버 목록 핑은 게임 진단 메뉴에서 따로 측정합니다. ICMP 무응답만으로 게임 패킷 손실을 확정하지 않습니다. FPS와 JVM GC는 직접 측정하지 않습니다.

기록은 로컬에 저장됩니다. 보고서에 장치와 실행 중인 프로그램 이름이 포함될 수 있으므로 공유 전에 내용을 확인하세요.

## 빌드 및 QA

Windows x64와 .NET Framework 4.8 환경을 권장합니다. 프로젝트 폴더에서 명령 프롬프트를 열고 실행합니다.

```bat
build.cmd
```

빌드 결과는 `Doctor.exe`입니다. 테스트용 빌드는 다음 명령을 사용합니다.

```bat
build.cmd /define:QA
start /wait Doctor.exe --qa
```

테스트 결과는 qa.log에 기록됩니다. `--integration`은 실제 외부 통신을 포함하는 65초 통합 검사입니다. QA 결과와 실측 파일은 공개 저장소에 올리지 마세요.
