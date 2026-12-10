# JsonToCSharp

[English overview](../README.md) | [한국어 개요](../README.ko.md) | [전체 사용 가이드](../docs/Usage.ko.md)

[ExcelToJson](../ExcelToJson/README.md)이 만든 필드 정의와 enum 참조 정보를 읽어 C# 템플릿·컨테이너·로더를 생성하는 .NET 10 도구입니다. 데이터 JSON 자체를 입력으로 사용하지 않습니다.

## 설정

실행 파일 폴더의 `config.json`을 채웁니다. 저장소의 설정은 프로젝트별 값이 비워져 있습니다. 아래 상대 경로는 배치 예시입니다.

```json
{
  "ReadRefPath": "..\\Exported",
  "GeneratedPath": "..\\..\\Share\\DataContainer\\Generated",
  "ProjectPath": "",
  "Namespace": "DataContainer",
  "CSharpTemplateFormatPath": "",
  "ClassNameSuffix": "Template"
}
```

| 설정 | 의미 |
| --- | --- |
| ReadRefPath | ExcelToJson의 OutputRefPath. ClassDefine과 Ref가 있는 폴더 |
| GeneratedPath | 생성 C# 전용 폴더 |
| Namespace | 생성 네임스페이스 접두사. 예시는 DataContainer.Generated |
| ProjectPath | 기존 설정 항목이며 현재 생성 경로에서는 사용하지 않음 |
| ClassNameSuffix | 테이블별 클래스·파일 이름 뒤에 붙일 말. 비우거나 생략하면 Template. Definition이면 `<테이블명>Definition`, 기본 클래스는 `DefinitionBase`, 컨테이너는 `DefinitionContainer`, 로더는 `DefinitionLoader`, 인터페이스는 `IDefinitionDeserializer`, 참조 연결은 `LinkDefinitionReferences()`, 로더 초기화는 `InitializeDefinitions()`, 상수는 `InvalidDefinitionId` |
| CSharpTemplateFormatPath | 사용자 지정 형식 JSON 경로. 비우거나 생략하면 기본 형식 사용 |

## 사용자 지정 형식

`CSharpTemplateFormatPath`로 C# 형식 문자열을 담은 JSON 파일을 지정합니다. 상대 경로는 작업 디렉터리가 기준입니다. 형식 JSON은 `GeneratedPath` 밖에 둡니다. 전체 키와 기본 문자열은 [DefaultCSharpTemplateFormat](../Shared/CsharpTemplateFormat.cs)을 참고합니다.

기존 형식을 옮길 때는 고정된 클래스와 메서드 이름을 아래 치환 인자로 바꿉니다.

| 형식 키 | 치환 인자 |
| --- | --- |
| `TemplateFormat` | `{0}` 생성 클래스 이름, `{1}` 내부 클래스 코드, `{2}` 속성 코드, `{3}` 참조 연결 메서드 코드, `{4}` 기본 클래스 이름 |
| `OverrideMakeRefTemplateFormat` | `{0}` 참조 연결 메서드 본문, `{1}` 접미사. 메서드 이름은 `Link{1}References` |
| `FindRefFormat` | `{0}` 참조 대상 클래스 이름, `{1}` 조회 키 식, `{2}` 참조 속성 식, `{3}` 오류 처리 코드, `{4}` 컨테이너 클래스 이름 |
| `FindRefListFormat` | `{0}` 키 목록, `{1}` 반복 변수, `{2}` 조회 키 식, `{3}` 참조 대상 클래스 이름, `{4}` 참조 목록 속성, `{5}` 오류 처리 코드, `{6}` 컨테이너 클래스 이름 |
| `FindRefInChildForamt` | `{0}` 부모 목록 속성, `{1}` 멤버의 조회 키 이름, `{2}` 멤버의 참조 속성 이름, `{3}` 참조 대상 클래스 이름, `{4}` 오류 처리 코드, `{5}` 컨테이너 클래스 이름 |
| `TemplateBaseFormat` | `{0}` 생성 네임스페이스, `{1}` 기본 클래스 이름, `{2}` 접미사 |
| `TemplateContainerFormat` | `{0}` 생성 네임스페이스, `{1}` 기본 클래스 이름, `{2}` 컨테이너 클래스 이름, `{3}` 접미사 |

참조 대상 클래스 이름에는 접미사가 이미 들어 있습니다. `FindRefFormat`의 조회식은 `{4}<{0}>.Find({1})`으로 작성합니다. `FindRefInChildForamt`는 현재 JSON 키의 표기입니다.

## 실행과 결과

ExcelToJson이 오류 없이 완료된 뒤 실행 파일 폴더에서 실행합니다.

```powershell
.\JsonToCSharp.exe --no-pause
```

Release는 작업 디렉터리의 `config.json`, Debug는 작업 디렉터리 기준 `../../../config.json`을 읽습니다. 설정 내부의 상대 경로도 작업 디렉터리가 기준입니다. `--no-pause`를 생략하면 마지막에 키 입력을 기다립니다.

| 생성 파일 | 역할 |
| --- | --- |
| `<테이블명><ClassNameSuffix>.cs` | 필드, 반복 목록, 필수 참조 속성 |
| `Base<ClassNameSuffix>.cs` | `<ClassNameSuffix>Base` 기본 클래스(기본값 BaseTemplate.cs의 TemplateBase). Id·Name과 기본 동작 |
| `<ClassNameSuffix>Container.cs` | Id·Name 조회와 데이터 보관 |
| `<ClassNameSuffix>Loader.cs` | 전체 JSON 로드·참조 연결, I<ClassNameSuffix>Deserializer |

소비 프로젝트는 `ITemplateDeserializer`를 구현하고 `TemplateLoader.Load(...)` 후 `TemplateLoader.InitializeTemplates()`(ClassNameSuffix가 Definition이면 `IDefinitionDeserializer`, `DefinitionLoader.InitializeDefinitions()`)을 호출합니다. enum을 사용하면 문자열 enum 역직렬화도 처리해야 합니다. [생성물 사용 안내](../docs/Usage.ko.md#jsontocsharp-설정과-생성물)를 참고합니다.

## 주의 사항

- 생성 코드를 모두 준비하고 출력 파일 쓰기가 끝난 뒤 `GeneratedPath`의 오래된 파일을 정리합니다. 직접 작성한 파일은 별도 폴더에 둡니다.
- 예외 처리 뒤에도 완료 문구를 출력합니다. 완료 문구나 종료 코드만으로 성공을 판단하지 않습니다.

[전체 사용법](../docs/Usage.ko.md)
