using UnityEngine;

public class GenericFunctions : MonoBehaviour
{
    public static string RandomName(int nameLength)
    {
        string caracteres = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        string nombre = "";
        for (int i = 0; i < nameLength; i++)
        {
            int index = Random.Range(0, caracteres.Length);
            nombre += caracteres[index];
        }
        return nombre;
    }
}
