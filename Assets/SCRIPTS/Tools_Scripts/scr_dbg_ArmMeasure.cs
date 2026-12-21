using UnityEngine;

// Диагностика длины рук. Ничего не меняет в игре, только считает и показывает числа в инспекторе.
// Повесьте на любой объект (например PLAYER_blender) и заполните ссылки.
public class scr_dbg_ArmMeasure : MonoBehaviour
{
    [System.Serializable]
    public class ArmData
    {
        [Header("Ссылки (заполнить)")]
        public Transform shoulder;   // кость shoulder_2 (плечо -> локоть)
        public Transform elbow;      // кость arm (локоть -> кисть)
        public Transform wrist;      // кость wrist_mid (кисть)
        public Transform handTarget; // цель IK (L_hand_target / R_hand_target)

        [Header("Результат (только для просмотра)")]
        public float modelArmLength; // длина руки модели, м
        public float currentReach;   // сейчас: расстояние от плеча модели до цели, м
        public float maxReach;       // максимум за время теста, м
        public float reachRatio;     // maxReach / modelArmLength (нужное удлинение / сжатие)
        public Vector3 shoulderToCamera; // положение плеча в системе камеры (x вбок, y вверх, z вперёд)
    }

    [Header("Камера")]
    [SerializeField] private Transform cameraTransform;

    [Header("Руки")]
    [SerializeField] private ArmData leftArm;
    [SerializeField] private ArmData rightArm;

    private void Update()
    {
        Measure(leftArm);
        Measure(rightArm);
    }

    private void Measure(ArmData arm)
    {
        if (arm.shoulder == null || arm.elbow == null || arm.wrist == null || arm.handTarget == null) return;

        // Длина руки модели по мировым координатам (учитывает масштаб)
        arm.modelArmLength =
            Vector3.Distance(arm.shoulder.position, arm.elbow.position) +
            Vector3.Distance(arm.elbow.position, arm.wrist.position);

        arm.currentReach = Vector3.Distance(arm.shoulder.position, arm.handTarget.position);
        arm.maxReach = Mathf.Max(arm.maxReach, arm.currentReach);

        if (arm.modelArmLength > 0.0001f)
        {
            arm.reachRatio = arm.maxReach / arm.modelArmLength;
        }

        if (cameraTransform != null)
        {
            arm.shoulderToCamera = cameraTransform.InverseTransformPoint(arm.shoulder.position);
        }
    }

    // Сброс максимумов перед новым тестом (правый клик на компонент)
    [ContextMenu("Сбросить максимумы")]
    private void ResetMax()
    {
        leftArm.maxReach = 0f;
        rightArm.maxReach = 0f;
    }
}
