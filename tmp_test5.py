import subprocess, json, sys
sys.stdout.reconfigure(encoding='utf-8')
BASE='http://localhost:5000'
def run(args):
    r = subprocess.run(args, capture_output=True)
    return (r.stdout or b'').decode('utf-8', errors='replace').strip()
def curl(args): return run(['curl.exe','-s']+args)
def login(cookie_file, username, password):
    body = json.dumps({"username":username,"password":password})
    return curl(['-c',cookie_file,'-X','POST',BASE+'/api/auth/login','-H','Content-Type: application/json','--data-binary',body,'-w','\nHTTP_STATUS:%{http_code}'])
login('D:/c_p12.txt','player12','Abc@123')
body = json.dumps({"guildId":1})
print(curl(['-b','D:/c_p12.txt','-X','POST',BASE+'/api/join-requests','-H','Content-Type: application/json','--data-binary',body,'-w','\nHTTP_STATUS:%{http_code}']))
# cleanup
my = json.loads(curl(['-b','D:/c_p12.txt',BASE+'/api/join-requests/my']))
pending = [r for r in my if r['status']=='Pending']
if pending:
    print(curl(['-b','D:/c_p12.txt','-X','POST',f"{BASE}/api/join-requests/{pending[0]['requestId']}/cancel",'-w','\nHTTP_STATUS:%{http_code}']))
