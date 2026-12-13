# Pruebas de carga y estrés

Instala las dependencias desde esta carpeta con `pip install -r requirements.txt` antes de ejecutar las pruebas. Los siguientes comandos deben ejecutarse desde la raíz del repositorio. Locust usará el shape indicado para controlar el número de usuarios y la duración.

## Modo web interactivo

Carga constante (20 usuarios durante 2 minutos):

```powershell
locust -f tests/performance/locustfile.py,tests/performance/load_test.py --host http://localhost:5000
locust -f tests/performance/locustfile.py,tests/performance/load_test.py --host http://<IP_MV>:5000
```

Para la prueba escalonada (20 usuarios iniciales, +20 cada 20 segundos), sustituye `load_test.py` por `stress_test.py` en cualquiera de los comandos.

## Modo headless con informes CSV y HTML

```powershell
locust -f tests/performance/locustfile.py,tests/performance/load_test.py --host http://localhost:5000 --headless --csv stagepass-local-load --html stagepass-local-load.html
locust -f tests/performance/locustfile.py,tests/performance/load_test.py --host http://<IP_MV>:5000 --headless --csv stagepass-vm-load --html stagepass-vm-load.html
```

Para exportar la prueba de estrés, sustituye `load_test.py` por `stress_test.py` y cambia los prefijos de salida (`stagepass-local-stress` o `stagepass-vm-stress`). Locust genera los ficheros CSV y el informe HTML en el directorio desde el que se ejecuta.
