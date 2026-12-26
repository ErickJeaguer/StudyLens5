# Seguridad de StudyLens 5

Para un fallo que afecte a la seguridad, busca la opción de notificación privada en la pestaña Security de GitHub. Si no está disponible, solicita un canal privado sin publicar detalles técnicos ni datos afectados. Para otros errores puedes abrir un issue.

Indica versión, edición de Windows, pasos con datos inventados, comportamiento esperado y resultado observado. No adjuntes claves, bancos, perfiles, copias de seguridad ni capturas sin revisar.

Ante una filtración de clave, revócala en el proveedor, revisa el consumo y configura una nueva solo en un equipo de confianza. Si recibes un ejecutable dudoso, evita abrirlo. Confirma su origen y compara su SHA-256 con el que hayas recibido por un canal independiente de confianza.

## Preparación de paquetes

Crea cada entrega desde una carpeta limpia. No comprimas un directorio donde hayas ejecutado la aplicación. Revisa la lista completa de archivos, incluido el contenido de los archivos ocultos. El archivo .gitignore no protege un ZIP ni retira archivos del historial de Git.

El código para Windows de 64 bits se compila desde src con Build.ps1 y .NET Framework 4.8. Esta compilación no lleva firma de editor. Revisa cualquier cambio al script antes de ejecutarlo.
