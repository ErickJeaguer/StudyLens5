# StudyLens 5

Una aplicación de escritorio para Windows que convierte tus preguntas en sesiones de práctica. Guarda respuestas, comprueba lo que recuerdas y vuelve a intentar las que fallaste. El banco funciona sin conexión y empieza vacío.

**Beta pública** · C# · WPF · SQLite · Interfaz en español

## Compilar en Windows

Necesitas Windows 10 u 11 de 64 bits, .NET Framework 4.8 y PowerShell. Puedes descargar el ZIP desde **Code → Download ZIP** y extraerlo en una carpeta donde tengas permiso de escritura. Si usas Git, clona el repositorio y ejecuta estos comandos desde la raíz del proyecto.

```powershell
powershell.exe -NoProfile -File .\src\Build.ps1
.\StudyLens5.exe
```

Revisa el script antes de ejecutarlo. El ejecutable se genera en la raíz. El proyecto usa componentes de Windows y no requiere instalar paquetes de NuGet. Si tu sistema bloquea el script, revisa la política de ejecución de tu equipo.

## Tu primera pregunta

En **Resolver**, pega este ejemplo y pulsa **Solo guardar**.

```text
¿Cuánto es 6 × 7?
a. 36
b. 42
La respuesta correcta es: 42
```

En **Simulador**, elige **Todas → Comenzar**. Si fallas, la pregunta aparecerá en **Repaso** hasta que aciertes. Las sugerencias sin confirmar quedan fuera de la calificación.

## Qué puedes hacer

- Buscar por tema o enunciado, guardar favoritos y corregir respuestas.
- Leer preguntas de prácticas autorizadas desde Chrome o pegarlas como texto.
- Consultar estadísticas, exportar una página HTML y respaldar el banco.
- Usar el tema claro, oscuro o del sistema y reducir la ventana para estudiar junto al navegador.

## Privacidad e integración opcional

Para estudiar en modo local, deja vacía la clave en **Ajustes**. La integración de Gemini está destinada a desarrolladores adultos que cumplan las [condiciones de Google](https://ai.google.dev/gemini-api/terms). Configurar una clave permite enviar preguntas y opciones a Google y puede generar cargos. No actives esta integración para aplicaciones dirigidas a menores o que probablemente utilicen menores.

Los datos se guardan en `Datos` junto al ejecutable. El perfil de Windows se comparte entre instalaciones de StudyLens 5 de la misma cuenta. Revisa los ajustes si ya usaste otra copia. No adjuntes bancos, claves, perfiles ni capturas privadas a los informes de errores.

## Documentación

[Guía de uso](LEEME.txt) · [Privacidad](PRIVACIDAD.txt) · [Términos de la beta](TERMINOS_Y_CONDICIONES.txt) · [Seguridad](SECURITY.md)

Proyecto personal, independiente y experimental. El código está disponible para consulta y uso conforme a los términos de la beta. Aún no se ha adoptado una licencia de código abierto.
