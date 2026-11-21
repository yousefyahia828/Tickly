import { loginMarkup } from '../../markup';

function Login() {
  return <div dangerouslySetInnerHTML={{ __html: loginMarkup }} />;
}

export default Login;
