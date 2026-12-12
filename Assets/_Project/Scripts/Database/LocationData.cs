using System;

/// <summary>
/// Data model representing a campus location in PMJWay (matches Firestore 'locations' documents).
/// </summary>
[Serializable]
public class LocationData
{
    public string id;
    public string locationName;   // e.g., "Makmal Komputer 1"
    public string block;          // e.g., "Blok A"
    public string floor;          // e.g., "Tingkat 2"
    public string category;       // e.g., "Makmal", "Kelas", "Surau", "Kafe"
    public string status;         // "Dibuka" or "Ditutup"
    public string description;    // e.g., "Makmal utama DIT."
    public string photoUrl;       // Optional URL or resource name for Location Details screen

    // Optional AR world coordinates captured from the Admin Portal
    public bool hasCoordinates;
    public float posX;
    public float posZ;
}
