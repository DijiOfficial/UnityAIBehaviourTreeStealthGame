using UnityEngine;

public interface IAttack
{
    public void Attack(Vector3 direction);
}

public interface ILockable
{
    public Transform LockOn();
    public void LockOff();
}

public interface IDamageable
{
    public void TakeDamage();
}
