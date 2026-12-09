using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class ProjectileLauncher : MonoBehaviour
{
    public GameObject projectilePrefab;
    public Transform firePoint;
    public float fireCooldown = 0.5f;
    private float nextShotTime;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip projectileThrowClip;

    public GameManager GameManager;
    void Start()
    {
        // Automatically find the GameManager in the scene at runtime
        GameManager = FindAnyObjectByType<GameManager>();
    }

    void Update()
    {
        if(Keyboard.current != null && Keyboard.current.wKey.wasPressedThisFrame
            && Time.time >= nextShotTime && GameManager.CanShoot()) 
        {
            Shoot();
        }
    }

    void Shoot()
    {
        Instantiate(projectilePrefab, firePoint.position, firePoint.rotation);
        PlayClip(projectileThrowClip);
        GameManager.shotFired();
        nextShotTime = Time.time + fireCooldown;
    }
    public void PlayClip(AudioClip clip)
    {
        if (clip != null)
        {
            AudioSource.PlayClipAtPoint(clip, transform.position);
        }
    }
}   
