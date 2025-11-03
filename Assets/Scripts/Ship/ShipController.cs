/*
 * 이 스크립트는 선박의 물리적 움직임을 제어합니다.
 */

using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(ShipState))] //ShipState 컴포넌트를 반드시 포함하도록 지정
public class ShipController : NetworkBehaviour
{
    [Header("Boat Tuning")]
    [SerializeField] float fMaxSpeed = 8.0f;        // 최대 속도
    [SerializeField] float fSailPower = 3.0f;       // 돛의 힘
    [SerializeField] float fRudderPower = 30.0f;    // 키의 힘(초당 회전 각도)
    [SerializeField] float fDragK = 0.2f;           // 항력 계수

    ShipState shipState = null; // ShipState 컴포넌트 참조
    Vector2 vWind = new(1.0f, 0.0f); // 바람 벡터 (임시 고정값, 나중에 환경 시스템에서 받아올 예정)

    private void Awake()
    {
        shipState = GetComponent<ShipState>();
    }

    // FixedUpdate is called at a fixed interval and is independent of frame rate. Put physics code here.
    private void FixedUpdate()
    {
        if (!IsServer) return; // 서버에서만 물리 계산 수행

        // 앵커 감속 기능
        if(shipState.anchorDown.Value) 
        {
            // 닻이 내려져 있으면 속도를 서서히 감소시킴
            shipState.speed.Value = Mathf.MoveTowards(shipState.speed.Value, 0.0f, 4.0f * Time.fixedDeltaTime); //
        }

        // TODO : 기간이 충분하다면 게임성을 위해 더 현실적인 모델로 교체해야함
        // 아케이드 모델링, 시뮬레이션 모델링 중 선택 가능하도록 옵션 추가 고려

        /*
         * [시뮬레이션 모델]
         * - 돛(Sails)에 가해지는 힘
         *  - 겉보기 바람(Apparent Wind)
         *  - 받음각(Angle of Attack, AOA)
         *  - 양력(Lift) & 항력(Drag)
         *  - 돛의 면적 및 형태(Sail Area & Shape), 삼각돛 및 평돛(스퀘어 세일) 구분
         *  - 돛의 각도(Sail Angle)
         * - 선체(Hull)에 가해지는 힘
         *  - 유체 역학적 저항(Hydrodynamic Drag)
         *  - 횡저항(Lateral Resistance)
         *  - 힐링 모멘트(Heeling Moment) vs 복원 모멘트(Righting Moment)
         *  - 관성(Inertia), 질량(Mass)
         *  - 조타력(Rudder Force)
         *  
         * [아케이드 모델]
         * - 돛 (Sails)에 가해지는 힘
         *  - 상대적 바람 방향 (Relative Wind Direction)
         *  - 돛 상태 (Sail State)
         *  - 바람 세기 (Wind Strength)
         * - 선체 (Hull)에 가해지는 힘
         *  - 최대 속도 (Max Speed)
         *  - 선회율 (Turn Rate / Turning Speed)
         *  - 단순 저항 (Simple Drag)
         *  - 파도 영향 (Wave Impact)
         */

        /*
         * 돛의 힘과 관련된 변수
         * - Centre of effort
         * - Apparent wind angle from course over ground
         * - Angle of attack on jib
         * - Angle of attack on main
         * - Heel angle
         * - Heel force
         * - Vertical aerodynamic force
         * - Vertical moment arm
         * 선체에 가해지는 힘과 관련된 변수
         * - Centre of Lateral resistance
         * - Centre of buoyancy
         * - Centre of gravity
         * - Leeway angle
         * - Total hydrodynamic force on hull
         * - Hydrodynamic lift
         * - Hydrodynamic lateral force
         * - Hydrodynamic resistance
         * - Hydrostatic displacement weight
         * - Buoyancy force
         * - Horizontal moment arm
         */

        // 현재 사용중인 풍력 추진 모델링은 사풍(횡풍) 성분을 사용하는 방식(버그로 인해 임시 사용)
        // 진행 방향(전방)
        Vector2 forward = new(Mathf.Cos(shipState.heading.Value * Mathf.Deg2Rad),
                              Mathf.Sin(shipState.heading.Value * Mathf.Deg2Rad));

        // 돛 방향 (선체 전방을 기준으로 sailAngle만큼 회전)
        Vector2 sailDir = f_Rotate(forward, shipState.sailAngle.Value * Mathf.Deg2Rad);

        // 바람 방향(정규화) - 추후 WindManager로 대체 예정
        Vector2 windDir = vWind.sqrMagnitude < 1e-6f ? Vector2.right : vWind.normalized;

        // 사풍(횡풍) 성분을 사용: sailDir의 수직 벡터(=퍼프)와 바람의 내적 절댓값
        // 수직 벡터: ( -y, x )
        Vector2 sailPerp = new(-sailDir.y, sailDir.x);
        float crossWind = Mathf.Abs(Vector2.Dot(windDir, sailPerp)); // 0~1

        // TODO: 역풍/순풍 보정시 forward와 windDir의 내적으로 살짝 가중치 조정 가능
        // float headTail = Mathf.Clamp01(0.6f + 0.4f * Mathf.Max(0f, Vector2.Dot(windDir, forward)));
        // float windEff = crossWind * headTail;

        float windEff = crossWind;

        // 정박 중이면 추진력 0
        float thrust = (shipState.anchorDown.Value ? 0.0f : windEff) * fSailPower;

        // 속도 적분 (항력 포함)
        float drag = shipState.speed.Value * fDragK;
        shipState.speed.Value = Mathf.Clamp(
            shipState.speed.Value + (thrust - drag) * Time.fixedDeltaTime,
            0, fMaxSpeed
        );

        // 선회(속도 비례 증폭)
        float turnRate = fRudderPower * shipState.rudderAngle.Value
                       * (0.5f + 0.5f * (shipState.speed.Value / fMaxSpeed));
        shipState.heading.Value = (shipState.heading.Value + turnRate * Time.fixedDeltaTime + 360.0f) % 360.0f;

        // 실제 이동(서버) → NetTransform 복제
        transform.position += Quaternion.Euler(0, shipState.heading.Value, 0)
                            * Vector3.forward * shipState.speed.Value * Time.fixedDeltaTime;
        transform.rotation = Quaternion.Euler(0, shipState.heading.Value, 0);

        /* [이전 모델(돛과 바람의 일치도 기반 추진력 모델링)]
        Vector2 forward = new(Mathf.Cos(shipState.heading.Value * Mathf.Deg2Rad), Mathf.Sin(shipState.heading.Value * Mathf.Deg2Rad));
        Vector2 sailDir = f_Rotate(forward, shipState.sailAngle.Value * Mathf.Deg2Rad); // 돛의 방향 벡터
        
        float windEff = Mathf.Max(0, Vector2.Dot(vWind.normalized, sailDir.normalized)); // 돛과 바람의 방향이 얼마나 일치하는지 계산
        float thrust = (shipState.anchorDown.Value ? 0.0f : windEff) * fSailPower; // 일치정도를 통해 추진력 계산

        // 속도 적분
        float drag = shipState.speed.Value * fDragK;
        shipState.speed.Value = Mathf.Clamp(shipState.speed.Value + (thrust - drag) * Time.fixedDeltaTime, 0, fMaxSpeed);

        // 선회 (속도 비례 증폭)
        float turnRate = fRudderPower * shipState.rudderAngle.Value * (0.5f + 0.5f * (shipState.speed.Value / fMaxSpeed));
        shipState.heading.Value = (shipState.heading.Value + turnRate * Time.fixedDeltaTime + 360.0f) % 360.0f;

        // 실제 이동(서버) → NetworkTransform이 복제하는 방식
        transform.position += Quaternion.Euler(0, shipState.heading.Value, 0) * Vector3.forward * shipState.speed.Value * Time.fixedDeltaTime;
        transform.rotation = Quaternion.Euler(0, shipState.heading.Value, 0);
        */
    }

    // 주어진 벡터를 rad 라디안만큼 회전시킨 벡터를 반환
    Vector2 f_Rotate(Vector2 inputVector, float rad)
    {
        float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad); // 회전 행렬 성분 계산
        return new(cos * inputVector.x - sin * inputVector.y, sin * inputVector.x + cos * inputVector.y); // 회전 변환 적용
    }
}
