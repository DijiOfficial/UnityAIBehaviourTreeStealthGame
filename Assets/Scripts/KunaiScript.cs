using UnityEngine;
using UnityEngine.AI;

public class KunaiScript : BulletScript
{ 
    [SerializeField] private float rotateSpeed = 95;
    [SerializeField] private float speed = 95;
    [SerializeField] private float maxDistancePredict = 100;
    [SerializeField] private float minDistancePredict = 5;
    [SerializeField] private float maxTimePrediction = 5;
    [SerializeField] private float deviationAmount = 50;
    [SerializeField] private float deviationSpeed = 2;

    private Rigidbody _rb;
    private NavMeshAgent _target;
    private Vector3 _standardPrediction, _deviatedPrediction;
    
    public void SetTarget(NavMeshAgent target) 
    {
        _target = target;
    }
    private void Awake() 
    {
        _rb = GetComponent<Rigidbody>();
    }
    
    private void FixedUpdate() 
    {
        if (!_target) return;
        
        _rb.AddForce(transform.forward * speed, ForceMode.Acceleration);
        
        float leadTimePercentage = Mathf.InverseLerp(minDistancePredict, maxDistancePredict, Vector3.Distance(transform.position, _target.transform.position));

        PredictMovement(leadTimePercentage);
        AddDeviation(leadTimePercentage);
        Rotate();
    }

    private void PredictMovement(float leadTimePercentage) 
    {
        float predictionTime = Mathf.Lerp(0, maxTimePrediction, leadTimePercentage);
        _standardPrediction = _target.transform.position + new Vector3(0, 1.0f, 0) + _target.velocity * predictionTime;
    }

    private void AddDeviation(float leadTimePercentage) 
    {
        Vector3 deviation = new(Mathf.Cos(Time.time * deviationSpeed), 0, 0);
        Vector3 predictionOffset = transform.TransformDirection(deviation) * (deviationAmount * leadTimePercentage);
    
        _deviatedPrediction = _standardPrediction + predictionOffset;
    }

    private void Rotate() 
    {
        Vector3 heading = _deviatedPrediction - transform.position;
        Quaternion rotation = Quaternion.LookRotation(heading);
        _rb.MoveRotation(Quaternion.RotateTowards(transform.rotation, rotation, rotateSpeed * Time.deltaTime));
    }
}
