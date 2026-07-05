let scene, camera, renderer, controls, mesh;

function init3D() {
    const container = document.getElementById('viewer-container');
    
    if (renderer) return;

    scene = new THREE.Scene();
    scene.background = new THREE.Color(0x1a1a2e);

    camera = new THREE.PerspectiveCamera(45, container.clientWidth / container.clientHeight, 0.1, 1000);
    camera.position.set(0, -100, 100);

    renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
    renderer.setSize(container.clientWidth, container.clientHeight);
    renderer.domElement.id = 'webgl-canvas';
    container.appendChild(renderer.domElement);

    const ambientLight = new THREE.AmbientLight(0x404040, 2);
    scene.add(ambientLight);
    
    const dirLight1 = new THREE.DirectionalLight(0xffffff, 1);
    dirLight1.position.set(100, 100, 100);
    scene.add(dirLight1);

    const dirLight2 = new THREE.DirectionalLight(0xffffff, 0.5);
    dirLight2.position.set(-100, -100, -100);
    scene.add(dirLight2);

    controls = new THREE.OrbitControls(camera, renderer.domElement);
    controls.enableDamping = true;
    controls.dampingFactor = 0.05;

    window.addEventListener('resize', onWindowResize, false);
    animate();
}

function clearMesh() {
    if (mesh && scene) {
        scene.remove(mesh);
        if (mesh.isGroup) {
            mesh.traverse(child => {
                if (child.geometry) child.geometry.dispose();
                if (child.material) {
                    if (Array.isArray(child.material)) child.material.forEach(m => m.dispose());
                    else child.material.dispose();
                }
            });
        } else {
            if (mesh.geometry) mesh.geometry.dispose();
            if (mesh.material) mesh.material.dispose();
        }
        mesh = null;
    }
}

function prepareViewerFor(type) {
    const container = document.getElementById('viewer-container');
    
    document.getElementById('placeholder').style.display = 'flex';
    document.getElementById('placeholder').innerText = "Chargement en cours...";

    const svgImg = document.getElementById('svg-image');
    if (svgImg) container.removeChild(svgImg);

    if (type === '3D') {
        init3D();
        clearMesh();
        renderer.domElement.style.display = 'block';
    } else if (type === 'SVG') {
        if (renderer) renderer.domElement.style.display = 'none';
        clearMesh(); 
    }
}

function loadSTL(filePath) {
    prepareViewerFor('3D');
    sendMessageToCSharp({ command: 'LoadSTL', path: filePath });
}

function load3MF(filePath) {
    prepareViewerFor('3D');
    sendMessageToCSharp({ command: 'Load3MF', path: filePath });
}

function loadSVG(filePath) {
    prepareViewerFor('SVG');
    sendMessageToCSharp({ command: 'LoadSVG', path: filePath });
}

function onWindowResize() {
    if (camera && renderer) {
        const container = document.getElementById('viewer-container');
        camera.aspect = container.clientWidth / container.clientHeight;
        camera.updateProjectionMatrix();
        renderer.setSize(container.clientWidth, container.clientHeight);
    }
}

function animate() {
    if (!renderer || !scene || !camera) return;
    requestAnimationFrame(animate);
    if (controls) controls.update();
    renderer.render(scene, camera);
}

let currentFilePath = null;

if (window.chrome && chrome.webview) {
    chrome.webview.addEventListener('message', async event => {
        const msg = event.data;
        
        if (msg.type === 'FileList') {
            updateFileTree(msg.files);
            document.getElementById('current-folder-path').innerText = msg.folderPath || "Aucun dossier";
        }
        else if (msg.type === 'SettingsData') {
            document.getElementById('input-cura').value = msg.curaPath;
            document.getElementById('check-enable-tray').checked = msg.enableTray;
            document.getElementById('check-autostart').checked = msg.autoStart;
            document.getElementById('check-tray-start').checked = msg.trayStart;
        }
        else if (msg.type === 'STLData') {
            try {
                const buffer = await (await fetch('data:application/octet-stream;base64,' + msg.data)).arrayBuffer();
                const loader = new THREE.STLLoader();
                const geometry = loader.parse(buffer);
                
                document.getElementById('placeholder').style.display = 'none';

                const material = new THREE.MeshPhongMaterial({ 
                    color: 0x0f3460, 
                    specular: 0x111111, 
                    shininess: 200 
                });
                mesh = new THREE.Mesh(geometry, material);
                
                geometry.computeBoundingBox();
                const center = new THREE.Vector3();
                geometry.boundingBox.getCenter(center);
                mesh.position.sub(center);
                
                const size = new THREE.Vector3();
                geometry.boundingBox.getSize(size);
                const maxDim = Math.max(size.x, size.y, size.z);
                const fov = camera.fov * (Math.PI / 180);
                let cameraZ = Math.abs(maxDim / 2 / Math.tan(fov / 2));
                camera.position.set(0, -cameraZ, cameraZ);
                camera.lookAt(0,0,0);
                
                scene.add(mesh);
            } catch (err) {
                document.getElementById('placeholder').style.display = 'flex';
                document.getElementById('placeholder').innerText = "Erreur d'analyse 3D: " + err.message;
            }
        }
        else if (msg.type === '3MFData') {
            try {
                const buffer = await (await fetch('data:application/octet-stream;base64,' + msg.data)).arrayBuffer();
                const loader = new THREE.ThreeMFLoader();
                const group = loader.parse(buffer);
                
                document.getElementById('placeholder').style.display = 'none';

                mesh = group;
                
                const box = new THREE.Box3().setFromObject(group);
                const center = new THREE.Vector3();
                box.getCenter(center);
                group.position.sub(center);
                
                const size = new THREE.Vector3();
                box.getSize(size);
                const maxDim = Math.max(size.x, size.y, size.z);
                const fov = camera.fov * (Math.PI / 180);
                let cameraZ = Math.abs(maxDim / 2 / Math.tan(fov / 2));
                camera.position.set(0, -cameraZ, cameraZ);
                camera.lookAt(0,0,0);
                
                scene.add(group);
            } catch (err) {
                document.getElementById('placeholder').style.display = 'flex';
                document.getElementById('placeholder').innerText = "Erreur d'analyse 3MF: " + err.message;
            }
        }
        else if (msg.type === 'SVGData') {
            document.getElementById('placeholder').style.display = 'none';

            const fileUrl = 'data:image/svg+xml;base64,' + msg.data;
            const img = document.createElement('img');
            img.id = 'svg-image';
            img.src = fileUrl;
            img.style.maxWidth = '90%';
            img.style.maxHeight = '90%';
            img.style.objectFit = 'contain';
            img.style.margin = 'auto';
            img.style.display = 'block';
            
            document.getElementById('viewer-container').appendChild(img);
        }
        else if (msg.type === 'Error') {
            document.getElementById('placeholder').style.display = 'flex';
            document.getElementById('placeholder').innerText = "Erreur: " + msg.message;
        }
    });
}

function sendMessageToCSharp(message) {
    if (window.chrome && chrome.webview) {
        chrome.webview.postMessage(JSON.stringify(message));
    }
}

function updateFileTree(items) {
    const tree = document.getElementById('file-tree');
    tree.innerHTML = '';
    
    if (items.length === 0) {
        tree.innerHTML = '<p class="empty-state">Dossier vide.</p>';
        return;
    }

    items.forEach(item => {
        const div = document.createElement('div');
        div.className = 'file-item';
        
        let icon = '📄';
        if (item.isDirectory) {
            icon = item.name === '..' ? '⤴️' : '📁';
        } else if (item.extension === '.stl' || item.extension === '.3mf') {
            icon = '🧊';
        } else if (item.extension === '.svg') {
            icon = '🖼️';
        }
        
        div.innerHTML = `<span>${icon}</span> <span>${item.name}</span>`;
        div.onclick = () => {
            if (item.isDirectory) {
                sendMessageToCSharp({ command: 'NavigateFolder', path: item.path });
            } else {
                document.querySelectorAll('.file-item').forEach(el => el.classList.remove('active'));
                div.classList.add('active');
                
                currentFilePath = item.path;
                document.getElementById('file-actions').classList.remove('hidden');
                document.getElementById('current-filename').innerText = item.name;
                
                if (item.extension === '.stl') loadSTL(item.path);
                if (item.extension === '.3mf') load3MF(item.path);
                if (item.extension === '.svg') loadSVG(item.path);
            }
        };
        tree.appendChild(div);
    });
}

document.getElementById('btn-change-folder').addEventListener('click', () => {
    sendMessageToCSharp({ command: 'SelectFolder' });
});

document.getElementById('btn-settings').addEventListener('click', () => {
    sendMessageToCSharp({ command: 'GetSettings' });
    document.getElementById('modal-settings').classList.remove('hidden');
});

document.getElementById('btn-close-settings').addEventListener('click', () => {
    document.getElementById('modal-settings').classList.add('hidden');
});

document.getElementById('check-tray-start').addEventListener('change', (e) => {
    if (e.target.checked && !document.getElementById('check-enable-tray').checked) {
        e.target.checked = false;
        alert("Veuillez d'abord activer l'option 'Activer le Tray' !");
    }
});

document.getElementById('check-enable-tray').addEventListener('change', (e) => {
    if (!e.target.checked) {
        document.getElementById('check-tray-start').checked = false;
    }
});

document.getElementById('btn-save-settings').addEventListener('click', () => {
    const curaPath = document.getElementById('input-cura').value;
    const enableTray = document.getElementById('check-enable-tray').checked;
    const autoStart = document.getElementById('check-autostart').checked;
    const trayStart = document.getElementById('check-tray-start').checked;
    
    sendMessageToCSharp({ 
        command: 'SaveSettings', 
        curaPath: curaPath, 
        enableTray: enableTray,
        autoStart: autoStart, 
        trayStart: trayStart 
    });
    document.getElementById('modal-settings').classList.add('hidden');
});

document.getElementById('btn-open-cura').addEventListener('click', () => {
    if (currentFilePath) {
        const btn = document.getElementById('btn-open-cura');
        const originalText = btn.innerText;
        btn.innerText = "Lancement de Cura...";
        btn.disabled = true;
        
        sendMessageToCSharp({ command: 'OpenInCura', path: currentFilePath });
        
        setTimeout(() => {
            btn.innerText = originalText;
            btn.disabled = false;
        }, 5000);
    }
});

sendMessageToCSharp({ command: 'AppReady' });
